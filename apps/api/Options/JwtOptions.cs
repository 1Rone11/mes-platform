namespace MesApi.Options;

/// <summary>
/// JWT 配置。appsettings 里只留结构，Key 由环境变量 JWT__KEY 注入
/// （docker compose 的 environment 里写 Jwt__Key，.NET 的配置系统会自动映射成 Jwt:Key）。
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HS256 要求密钥 ≥ 32 字节，短了 Microsoft.IdentityModel 会直接抛异常。</summary>
    public const int MinKeyLength = 32;

    public string Issuer { get; set; } = "mes-api";
    public string Audience { get; set; } = "mes-web";
    public string Key { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 60;
    public int RefreshTokenDays { get; set; } = 7;
}