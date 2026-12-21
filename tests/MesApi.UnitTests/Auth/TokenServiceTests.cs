using System.IdentityModel.Tokens.Jwt;
using FluentAssertions;
using MesApi.Data.Entities;
using MesApi.Options;
using MesApi.Services;
using Microsoft.Extensions.Options;

namespace MesApi.UnitTests.Auth;

public class TokenServiceTests
{
    private static TokenService CreateService() =>
        new(Microsoft.Extensions.Options.Options.Create(new JwtOptions
        {
            Issuer = "mes-api",
            Audience = "mes-web",
            Key = new string('k', 32),       // 正好 32 字节，HS256 的下限
            AccessTokenMinutes = 60,
        }));

    /// <summary>spec.md R12：payload 含 sub/name/role/exp/iat，且不含任何 PII。</summary>
    [Fact]
    public void AccessToken_ContainsExpectedClaims_AndNoPii()
    {
        var user = new SysUser { Id = 7, Account = "admin", Role = "admin", DisplayName = "系统管理员" };

        var token = CreateService().CreateAccessToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        jwt.Payload.Should().ContainKey("sub").WhoseValue.ToString().Should().Be("7");
        jwt.Payload.Should().ContainKey("role").WhoseValue.ToString().Should().Be("admin");
        jwt.Claims.Should().Contain(c => c.Type == "role" && c.Value == "admin");
        jwt.Payload.Should().ContainKey("exp");
        jwt.Payload.Should().ContainKey("iat");

        jwt.Claims.Select(c => c.Type)
            .Should().NotContain(t => t.Contains("password", StringComparison.OrdinalIgnoreCase));
    }
}