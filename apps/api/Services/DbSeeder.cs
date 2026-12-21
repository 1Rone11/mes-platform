using MesApi.Data;
using MesApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MesApi.Services;

public static class DbSeeder
{
    public const string AdminAccount = "admin";
    public const string AdminPassword = "Admin@12345";

    public static async Task SeedAsync(MesDbContext db, IPasswordHasherService hasher, CancellationToken ct = default)
    {
        if (await db.SysUsers.AnyAsync(u => u.Account == AdminAccount, ct))
        {
            return;
        }

        db.SysUsers.Add(new SysUser
        {
            Account = AdminAccount,
            PasswordHash = hasher.Hash(AdminPassword),
            DisplayName = "系统管理员",
            Role = "admin",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        db.SysUsers.Add(new SysUser
        {
            Account = "operator01",
            PasswordHash = hasher.Hash("Operator@12345"),
            DisplayName = "一号操作工",
            Role = "operator",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        await db.SaveChangesAsync(ct);
    }
}