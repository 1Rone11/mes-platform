# TESTING.md

> 核心原则：**测试是"做完了"的唯一证据**。没有测试的功能不算完成，不管代码多漂亮。

## 1. 三个测试项目，各管一段

| 项目 | 测什么 | 是否连 DB | 数量目标 | 耗时预算 |
|---|---|---|---|---|
| `MesApi.UnitTests` | 纯逻辑 + 架构约束（NetArchTest） | ❌ | 5–8 | <2s |
| `MesApi.IntegrationTests` | 端点 → Service → DB 全链路 | ✅ 真 PG（Testcontainers） | 2–4 | <60s |

**不要**给 DTO、实体、`ApiResult` 这种纯数据类写测试——它们没有行为，测了只是复述定义。

## 2. TDD 的红-绿-重构（强制）

```
1. 从 spec.md 抄一条 Given/When/Then
2. 写测试 → 运行 → 看到它失败（红）
   ⚠️ 必须真的看到失败信息。如果一写就绿，说明这条场景已被覆盖，换一条
3. commit: "test: <场景> (红)"
4. 写最小实现让它变绿（不许顺手加别的功能）
5. commit: "feat: <功能>"
6. 重构（去重复、改名、抽方法）→ 测试仍绿
7. commit: "refactor: <做了什么>"
```

**在测试之前写的实现代码，一律删掉重来。** 没有例外。

## 3. 集成测试的固定骨架

```csharp
public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _pg = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")     // 版本写死，不用 :latest
        .WithDatabase("mes_test")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    public string ConnectionString => _pg.GetConnectionString();

    public Task InitializeAsync() => _pg.StartAsync();
    public Task DisposeAsync() => _pg.DisposeAsync().AsTask();
}

public class LoginTests : IClassFixture<PostgresFixture>
{
    private readonly ApiFactory _factory;
    public LoginTests(PostgresFixture pg) => _factory = new ApiFactory(pg.ConnectionString);

    [Fact]
    public async Task Login_WithValidCredentials_Returns200AndTokens()
    {
        // Arrange: 用 fixture 的库跑迁移 + 插种子用户
        // Act: client.PostAsJsonAsync("/api/v1/auth/login", new { account = "admin", password = "Admin@12345" })
        // Assert: 断言 status、code、token 非空、响应体不含 password
    }
}
```

**约定**：
- 用 `Migrate()` 建表，**不用** `EnsureCreated()`（后者跳过迁移，测不出迁移本身的问题）
- 每个测试类独立容器，不共享（隔离优先于速度）
- 断言用 FluentAssertions（`response.Code.Should().Be(0)`），比 `Assert.Equal` 报错信息好

## 4. 必须测的（关键路径清单）

| # | 场景 | 类型 | 状态 |
|---|---|---|---|
| 1 | 登录成功返回 token | IT | W1-D3 |
| 2 | 密码错误返回 401 且不泄露用户是否存在 | IT | W1-D3 |
| 3 | 无 token 访问返回 401 + ApiResult body | IT | W1-D4 |
| 4 | operator 越权返回 403 | IT | W1-D4 |
| 5 | 报工失败时 `done_qty` 不增加（事务回滚） | IT | W4 |
| 6 | 并发报工不丢更新 | IT | W5 |
| 7 | 密码哈希格式正确 | UT | W1-D2 |
| 8 | 令牌载荷含预期 claims 且无 PII | UT | W1-D3 |
| 9 | 状态机非法转换被拒（closed 再报工） | UT | W4 |
| 10 | 分层依赖无违规 | Arch | W1-D2 |

**明确不测**：GET 列表的字段名、DTO 映射、`ApiResult` 的序列化格式（框架保证）。

## 5. 断言质量

```csharp
// ❌ 弱断言：只要不是 500 就算过
Assert.True(response.StatusCode != HttpStatusCode.InternalServerError);

// ❌ 只断言状态码，没断言业务语义
Assert.Equal(200, (int)response.StatusCode);

// ✅ 断言状态码 + 业务码 + 关键字段
response.StatusCode.Should().Be(HttpStatusCode.OK);
body.Code.Should().Be(0);
body.Data!.AccessToken.Should().NotBeNullOrEmpty();
body.Data.ExpiresIn.Should().Be(3600);
```

**禁止**：`Assert.NotNull(x)` 作为唯一断言（等于什么都没测）。

## 6. 反模式清单

| 反模式 | 为什么错 |
|---|---|
| 测试之间共享静态状态 | 单跑绿、全跑红，排查 2 小时 |
| 用 `Thread.Sleep` 等异步 | 变慢且不稳；用 `await` 或轮询断言 |
| 测私有方法 | 说明该逻辑应该被抽到可测的类里 |
| 为了覆盖率写 `Assert.True(true)` | 污染报告，比没测更糟 |
| 集成测试连本地固定库 `5433` | 测试互相污染，并行必炸 |
| 忽略 flaky 测试（重跑就过） | 它一定会在关键时刻红一次 |

## 7. 运行

```bash
dotnet test                              # 全部
dotnet test tests/MesApi.UnitTests       # 只单元（秒级，改代码时常用）
dotnet test --filter "FullyQualifiedName~LoginTests"   # 单个类
dotnet test -c Release                   # CI 用
```
