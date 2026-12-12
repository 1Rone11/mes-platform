namespace MesApi.Data.Entities;

/// <summary>D3 会补 DbContext 映射与迁移；现在先给 PasswordHasher 一个泛型参数宿主。</summary>
public class SysUser
{
    public int Id { get; set; }
    public string Account { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string? RealName { get; set; }
    public bool IsEnabled { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}