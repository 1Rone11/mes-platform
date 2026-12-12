# ADR-0003 · 集成测试用 Testcontainers 起真 PostgreSQL，禁用 EF InMemory

- 状态：已采纳
- 日期：2026-12-11
- 决策者：本人

## 背景

项目当前 **0 个测试**。要开始 TDD，必须先决定测试怎么连数据库。

## 备选方案

| 方案 | 优点 | 缺点 |
|---|---|---|
| **A. Testcontainers + postgres:16-alpine（选）** | 与生产同版本同引擎；事务、索引、约束、并发全部真实 | 每个测试类起容器约 3–5s；需要本机/CI 有 Docker |
| B. EF Core InMemory | 极快，零依赖 | **不是数据库**：不支持事务、不支持唯一索引、不支持 `FOR UPDATE`、不支持原生 SQL |
| C. SQLite in-memory | 快，支持部分 SQL | 与 PG 方言差异大（`timestamptz`、`serial`、`ON CONFLICT` 都不通） |
| D. 连本地固定 PG（`127.0.0.1:5433`） | 无需容器 | 测试间互相污染；CI 上要额外起服务；并行跑必炸 |

## 决策

选 **A**。每个测试类通过 `PostgresFixture`（`IAsyncLifetime`）起一个独立容器，用 EF 迁移建表，测试结束销毁。

## 理由

1. **本项目的核心考点全在 InMemory 测不到的地方**：
   - 报工事务原子性（W4）——InMemory 的 `BeginTransaction` 是空实现，测了等于没测
   - 乐观锁 `DbUpdateConcurrencyException`（W5）——InMemory 不检查并发令牌
   - `SELECT ... FOR UPDATE` 行锁（W5）——InMemory 不支持原生 SQL
   - 唯一索引冲突（工单号重复）——InMemory 不强制唯一约束
2. **"假绿灯"是本项目最危险的失败模式**：测试全绿但线上一跑就错，会让你在 W7 才发现地基有问题。
3. **成本可控**：只写 6 个集成测试（auth 4 + report 1 + concurrency 1），累计容器启动开销约 30s。

## 后果

**正面**
- 测试结论可信，能作为"做完了"的证据
- 同一套 fixture 本地和 CI 行为一致

**负面（已接受）**
- `dotnet test` 从 2s 变 40s。**接受**：慢但真，比快但假好
- CI 需要 Docker（GitHub `ubuntu-latest` 自带）
- macOS 上 Docker Desktop 需分配 ≥4G 内存

**实施约定**
- 容器镜像版本**写死** `postgres:16-alpine`，不用 `:latest`（否则某天上游变更会让测试莫名红）
- 每个测试类一个容器（不用类内共享），保证隔离
- 迁移用 `dbContext.Database.Migrate()` 而非 `EnsureCreated()`（后者绕过迁移，测不出迁移本身的问题）

## 相关

- `ARCHITECTURE.md` §4
- `docs/conventions/TESTING.md`
