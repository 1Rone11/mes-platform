using System.Diagnostics.CodeAnalysis;
using MesApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MesApi.Data;

/// <summary>
/// SysUser 的映射单独放一个 partial 文件：原 MesDbContext.cs 是脚手架生成的，
/// 混着手写代码以后重新生成会被冲掉。partial 方法在 OnModelCreating 末尾被调用，时机正好。
/// </summary>
public partial class MesDbContext
{
    public DbSet<SysUser> SysUsers => Set<SysUser>();   // 用表达式体，不用再改上面的属性区

    // 不能改成 static：声明在脚手架生成的 MesDbContext.cs 里是非 static 的，两边签名必须一致，
    // 且重新跑 scaffolding 会冲掉那边的改动，所以这里做定点豁免。
    [SuppressMessage(
        "Performance",
        "CA1822:Mark members as static",
        Justification = "EF Core 脚手架生成的 partial 方法声明为非 static，实现侧不能单独改。")]
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SysUser>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("sys_user_pkey");
            entity.ToTable("sys_user", t =>
                // 取值合法性的最后一道防线：代码里写错 role 会在 INSERT 时炸，而不是悄悄存进去
                t.HasCheckConstraint("ck_sys_user_role", "role IN ('admin','supervisor','operator')"));

            entity.HasIndex(e => e.Account, "ix_sys_user_account").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Account).HasMaxLength(50).HasColumnName("account");
            entity.Property(e => e.PasswordHash).HasMaxLength(200).HasColumnName("password_hash");
            entity.Property(e => e.DisplayName).HasMaxLength(50).HasColumnName("display_name");
            entity.Property(e => e.Role).HasMaxLength(20).HasColumnName("role");
            entity.Property(e => e.WorkshopId).HasColumnName("workshop_id");
            entity.Property(e => e.IsActive).HasDefaultValue(true).HasColumnName("is_active");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp with time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.LastLoginAt)
                .HasColumnType("timestamp with time zone")
                .HasColumnName("last_login_at");
        });
    }
}