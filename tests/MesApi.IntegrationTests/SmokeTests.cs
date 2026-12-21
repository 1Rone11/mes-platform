using FluentAssertions;
using MesApi.IntegrationTests.Fixtures;
using System.Net;

namespace MesApi.IntegrationTests;
[Collection(ApiTestGroup.Name)]

public class SmokeTests
{
    private readonly ApiFixture _fixture;

    public SmokeTests(ApiFixture fixture) => _fixture = fixture;

    /// <summary>
    /// 全链路冒烟：容器起 PG → 跑迁移建表 → DI 注入 → 端点 → Service → EF 查询 → JSON。
    /// 故意打 /api/v1/work-orders 而不是 /api/v1/lines：
    /// 后者读的是 Common/DemoData.cs 里的静态 List，不碰数据库，测它等于什么都没测。
    /// </summary>
    [Fact]
    public async Task GetWorkOrders_HitsRealDatabase_Returns200()
    {
        await _fixture.Factory.MigrateAsync();
        var client = _fixture.Factory.CreateClient();
        var resp = await client.GetAsync("/api/v1/work-orders");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}