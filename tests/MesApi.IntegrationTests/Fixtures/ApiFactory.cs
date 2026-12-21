using MesApi.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MesApi.Services;
namespace MesApi.IntegrationTests.Fixtures;

/// <summary>
/// 把 API 的 DbContext 指向 Testcontainers 起的那个 PG，其余（中间件/端点/DI）走真实启动路径。
/// 用 ConfigureTestServices 而不是 ConfigureServices：它在应用自身注册之后执行，能可靠顶掉默认实现。
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public ApiFactory(string connectionString) => _connectionString = connectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<MesDbContext>>();
            services.RemoveAll<MesDbContext>();
            services.AddDbContext<MesDbContext>(o => o.UseNpgsql(_connectionString));
        });
    }

    /// <summary>真跑 EF 迁移建表，不用 EnsureCreated。</summary>
    public async Task MigrateAsync()
    {
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<MesDbContext>().Database.MigrateAsync();
    }
    
    /// <summary>
    /// 灌种子数据。生产环境走 Program.cs 的启动钩子，测试里必须显式调用 ——
    /// WebApplicationFactory 只复用到 builder.Build() 为止，app.Run() 之前的启动逻辑不保证执行。
    /// </summary>
    public async Task SeedAsync()
    {
        using var scope = Services.CreateScope();
        var sp = scope.ServiceProvider;
        await DbSeeder.SeedAsync(
            sp.GetRequiredService<MesDbContext>(),
            sp.GetRequiredService<IPasswordHasherService>());
    }


}