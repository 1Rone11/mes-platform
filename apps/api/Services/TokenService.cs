using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using MesApi.Data.Entities;
using MesApi.Options;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MesApi.Services;

public interface ITokenService
{
    string CreateAccessToken(SysUser user);

    /// <summary>refresh token：D3 只生成不校验；D4 接通 /auth/refresh，W2 落 sys_refresh_token 表。</summary>
    string CreateRefreshToken();
}

/// <summary>
/// 签发 JWT。刻意用 SecurityTokenDescriptor 而不是 new JwtSecurityToken(...)：
/// 后者的构造函数没有 IssuedAt，签出来的 token 缺 iat 声明（R12 会红）。
/// </summary>
public class TokenService : ITokenService
{
    private readonly JwtOptions _options;

    public TokenService(IOptions<JwtOptions> options) => _options = options.Value;

    public string CreateAccessToken(SysUser user)
    {
        var now = DateTime.UtcNow;

        // 统一用 JWT 短名（sub/name/role）而不是 ClaimTypes.* 长 URI：
        // JsonWebTokenHandler 不做 claim 类型映射（JwtSecurityTokenHandler 的 OutboundClaimTypeMap
        // 会把长 URI 改名），签发和校验看到的名字就是这里写的这几个。
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new Claim("name", user.Account),
            new Claim("role", user.Role),
        };

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(_options.AccessTokenMinutes),
            Subject = new ClaimsIdentity(claims),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key)),
                SecurityAlgorithms.HmacSha256),
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    public string CreateRefreshToken()
    {
        Span<byte> buffer = stackalloc byte[32];   // 256 位熵，猜不出来
        RandomNumberGenerator.Fill(buffer);
        return WebEncoders.Base64UrlEncode(buffer);   // 43 字符，可直接放 JSON / URL
    }
}