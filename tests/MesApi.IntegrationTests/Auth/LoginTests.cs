using System.Net;
using System.Text.Json;
using FluentAssertions;
using MesApi.IntegrationTests.Fixtures;

namespace MesApi.IntegrationTests.Auth;

/// <summary>
/// 001-auth R1 / R2。判定标准见 docs/specs/001-auth/spec.md，测试名与那里的 [IT] 一一对应。
/// </summary>
public class LoginTests : IClassFixture<ApiFixture>
{
    private const string AdminAccount = "admin";
    private const string AdminPassword = "Admin@12345";

    private readonly ApiFixture _fixture;

    public LoginTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Login_WithValidCredentials_Returns200AndTokens()
    {
        var client = await PrepareClientAsync();

        var resp = await client.PostAsJsonAsync("/api/v1/auth/login",
            new { account = AdminAccount, password = AdminPassword });

        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        var raw = await resp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(raw);
        var root = doc.RootElement;

        root.GetProperty("code").GetInt32().Should().Be(0);

        var data = root.GetProperty("data");
        data.GetProperty("accessToken").GetString().Should().NotBeNullOrWhiteSpace();
        data.GetProperty("refreshToken").GetString().Should().NotBeNullOrWhiteSpace();
        data.GetProperty("expiresIn").GetInt32().Should().Be(3600);
        data.GetProperty("user").GetProperty("role").GetString().Should().Be("admin");

        // 响应体里不能出现任何形式的密码字段
        raw.Should().NotContainEquivalentOf("password_hash");
        raw.Should().NotContainEquivalentOf("passwordHash");
    }

    private async Task<HttpClient> PrepareClientAsync()
    {
        await _fixture.Factory.MigrateAsync();
        await _fixture.Factory.SeedAsync();
        return _fixture.Factory.CreateClient();
    }
}