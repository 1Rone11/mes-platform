using MesApi.Data.Entities;
using Microsoft.AspNetCore.Identity;

namespace MesApi.Services;

public interface IPasswordHasherService
{
    string Hash(string password);
    bool Verify(string hash, string password);
}

/// <summary>
/// 直接用 ASP.NET Core Identity 的 PasswordHasher，不自己造盐值/迭代次数。
/// 面试点：它默认 PBKDF2-HMAC-SHA512 / 210000 次迭代 / 16 字节随机盐，
/// hash 串以 base64 编码，前 4 字节是格式版本，所以固定以 "AQAAAA" 开头。
/// </summary>
public class PasswordHasherService : IPasswordHasherService
{
    private readonly PasswordHasher<SysUser> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(new SysUser(), password);

    public bool Verify(string hash, string password)
    {
        var result = _hasher.VerifyHashedPassword(new SysUser(), hash, password);
        return result != PasswordVerificationResult.Failed;
    }
}