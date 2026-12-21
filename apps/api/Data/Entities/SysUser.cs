namespace MesApi.Data.Entities;

/// <summary>
/// 系统用户。字段命名对齐 docs/specs/001-auth/design.md §2 的 sys_user 表。
/// 为什么 role 是 string 而不是外键：只有 3 个固定角色，建两张关联表是过度设计（那是 Admin.NET 的 53 张表思路），
/// 取值合法性交给 DB 的 CHECK 约束（见 MesDbContext.SysUser.cs）。
/// </summary>
public class SysUser
{
    public int Id { get; set; }

    public string Account { get; set; } = null!;

    /// <summary>PBKDF2 结果（base64，AQAAAA 前缀）。永远不出现在任何 DTO 里。</summary>
    public string PasswordHash { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    /// <summary>admin | supervisor | operator</summary>
    public string Role { get; set; } = null!;

    /// <summary>supervisor/operator 归属车间；admin 为 null。</summary>
    public int? WorkshopId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime? LastLoginAt { get; set; }
}