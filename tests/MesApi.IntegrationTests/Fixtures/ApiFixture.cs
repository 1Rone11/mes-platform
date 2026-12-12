using Testcontainers.PostgreSql;

namespace MesApi.IntegrationTests.Fixtures;

/// <summary>
/// 一个 fixture 同时持有「容器」和「应用工厂」两个可释放对象。
/// 如果让测试类自己持有可释放字段，会触发 CA1001（本项目警告即错误）。
/// </summary>
public class ApiFixture : IAsyncLifetime
{
    // 4.x 起 PostgreSqlBuilder 必须显式传镜像；无参构造已标记 Obsolete，
    // 而本项目 TreatWarningsAsErrors=true，用无参会直接编译失败。
    private readonly PostgreSqlContainer _pg = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("mes_test")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    public ApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _pg.StartAsync();
        Factory = new ApiFactory(_pg.GetConnectionString());
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _pg.DisposeAsync();
    }
}