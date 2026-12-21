using MesApi.IntegrationTests.Fixtures;

namespace MesApi.IntegrationTests;

/// <summary>
/// 所有集成测试共用一个 PG 容器：Testcontainers 的启动是最贵的一步（15–25s）。
/// 代价是同一集合内的测试串行执行 —— 对共享一套库的测试来说这恰好是我们想要的。
/// </summary>
[CollectionDefinition(Name)]
public class ApiTestGroup : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}