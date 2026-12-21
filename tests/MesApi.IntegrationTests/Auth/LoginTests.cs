using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using MesApi.Common;
using MesApi.IntegrationTests.Fixtures;

namespace MesApi.IntegrationTests.Auth;

/// <summary>
/// 001-auth R1 / R2。判定标准见 docs/specs/001-auth/spec.md，测试名与那里的 [IT] 一一对应。
/// </summary>
[Collection(ApiTestGroup.Name)]
public class LoginTests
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

    [Fact]
    public async Task Login_WithWrongPassword_Returns401_AndSameMessageAsUnknownUser()
    {
        using var client = await PrepareClientAsync();
        using var wrongPassword = await client.PostAsJsonAsync("/api/v1/auth/login",
            new { account = AdminAccount, password = "wrong-password" });
        using var unknownUser = await client.PostAsJsonAsync("/api/v1/auth/login",
            new { account = "no-such-user", password = "wrong-password" });

        wrongPassword.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        unknownUser.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var wrongBody = JsonDocument.Parse(await wrongPassword.Content.ReadAsStringAsync());
        using var unknownBody = JsonDocument.Parse(await unknownUser.Content.ReadAsStringAsync());
        wrongBody.RootElement.GetProperty("code").GetInt32().Should().Be(40101);
        unknownBody.RootElement.GetProperty("code").GetInt32().Should().Be(40101);
        unknownBody.RootElement.GetProperty("message").GetString()
            .Should().Be(wrongBody.RootElement.GetProperty("message").GetString());
    }

    private async Task<HttpClient> PrepareClientAsync()
    {
        await _fixture.Factory.MigrateAsync();
        await _fixture.Factory.SeedAsync();
        return _fixture.Factory.CreateClient();
    }
}
