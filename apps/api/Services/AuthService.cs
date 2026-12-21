using MesApi.Contracts;
using MesApi.Data;
using MesApi.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MesApi.Services;

public enum LoginStatus
{
    Success,
    InvalidCredentials,
    AccountDisabled,
}

public record LoginOutcome(LoginStatus Status, LoginResult? Result);

public interface IAuthService
{
    Task<LoginOutcome> LoginAsync(string account, string password, CancellationToken ct = default);
}

public class AuthService : IAuthService
{
    // 进程启动时生成一次占位哈希，供「账号不存在」分支做等耗时校验
    private static readonly string DummyHash =
        new PasswordHasherService().Hash("dummy-password-never-matches");

    private readonly MesDbContext _db;
    private readonly IPasswordHasherService _hasher;
    private readonly ITokenService _tokens;
    private readonly int _expiresInSeconds;

    public AuthService(
        MesDbContext db,
        IPasswordHasherService hasher,
        ITokenService tokens,
        IOptions<JwtOptions> options)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
        var jwtOptions = options.Value;
        _expiresInSeconds = jwtOptions.AccessTokenMinutes * 60;
    }

    public async Task<LoginOutcome> LoginAsync(string account, string password, CancellationToken ct = default)
    {
        var user = await _db.SysUsers.FirstOrDefaultAsync(u => u.Account == account, ct);
        // 如果没有找到用户
        if (user == null)
        {
            _ = _hasher.Verify(DummyHash, password);
            return new LoginOutcome(LoginStatus.InvalidCredentials, null);
        }

        // 如果密码不对（先验证密码）
        if (!_hasher.Verify(user.PasswordHash, password))
        {
            return new LoginOutcome(LoginStatus.InvalidCredentials, null);
        }

        // 如果账号失效了
        if (!user.IsActive)
        {
            return new LoginOutcome(LoginStatus.AccountDisabled, null);
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        var accessToken = _tokens.CreateAccessToken(user);
        var refreshToken = _tokens.CreateRefreshToken();
        var userDto = new UserDto(user.Id, user.Account, user.DisplayName, user.Role);
        var result = new LoginResult(accessToken, refreshToken, _expiresInSeconds, userDto);

        return new LoginOutcome(LoginStatus.Success, result);
    }
}