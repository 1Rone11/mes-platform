# AGENTS.md

> 本文件是**地图**，不是手册。硬指标：**≤100 行**。只放「去哪找」和「红线」，任何细节都下沉到 `docs/`。
> 改本文件前先问：这条信息是不是「零上下文 Agent 必须先知道，否则一定做错」的？不是就写进对应文档。

## 1. 这个仓库是什么

制造业 MES 后端 + 前端，**单人 10 周作品集项目**，目标是春节后（2027-02-20）作为简历项目上线。
业务参照 `Admin.NET`（只读，不在本仓库），**不自研框架**，只实现核心闭环：工单 → 报工 → 良率。

一句话验收：**陌生人照着 `docs/ops/RUNBOOK.md` 能把仓库跑起来，并看到工单报工全流程。**

## 2. 文档地图（按需读，别全读）

| 我想知道 | 读这里 |
|---|---|
| 做什么、不做什么、验收标准 | `docs/product/PRODUCT.md` |
| 业务名词→表名/字段名 | `docs/product/glossary.md` |
| 分层、依赖方向、不可违反的约束 | `ARCHITECTURE.md` |
| 某个功能的具体验收场景（Given/When/Then） | `docs/specs/<feature>/spec.md` |
| 现在做到哪、下一个任务是什么 | `docs/exec-plans/active/W<n>.md` |
| 10 周整体排期 | `docs/exec-plans/PLAN-10W.md` |
| 为什么要这样决策（历史理由） | `docs/decisions/` |
| 代码风格 / 测试怎么写 / commit 怎么切 | `docs/conventions/` |
| 怎么部署、怎么回滚、出故障怎么办 | `docs/ops/RUNBOOK.md` |
| C# 知识点清单与自测题 | `docs/CSHARP_TRACK.md` |

## 3. 红线（违反即返工，不接受"这次特殊"）

1. **依赖方向单向**：`Endpoints/Controllers → Services → Data`。`Data` 层不得引用 `Services`，`Services` 不得引用 `Endpoints`。
2. **禁止先写实现后补测试**。每个功能的第一条 commit 必须是**会失败的测试**（红），commit message 以 `test:` 开头。
3. **禁止 `EF Core InMemory`**。所有涉及 DB 的测试必须连真 PostgreSQL。
4. **禁止 `async void`**、禁止 `.Result` / `.Wait()` 阻塞异步。
5. **禁止把 `Admin.NET` 的源码粘进本仓库**。可以参照结构，但每行都得是自己写的。
6. **禁止在 `appsettings.json` 里写真实密码**。密钥只走环境变量，`.env` 永不进 git。
7. **禁止 `services.AddScoped<MesDbContext>` 之外的生命周期改动**（DbContext 必须 Scoped）。

## 4. 常用命令

```bash
# 后端
dotnet build                      # 编译（根目录 dotnet build 即可）
dotnet test                       # 全部测试（Testcontainers 会自动起 PG）
dotnet run --project apps/api     # 本地跑，默认 http://localhost:5000，Swagger 在 /swagger
dotnet ef migrations add <Name> -p apps/api   # 生成迁移
dotnet ef database update -p apps/api          # 应用到库

# 前端（W3 起）
pnpm -C apps/web install
pnpm -C apps/web dev             # http://localhost:5173
pnpm -C apps/web build

# 本地数据库（复用宿主机已装的 PG 容器）
docker start mes-pg-local || docker run -d --name mes-pg-local -p 5433:5432 \
  -e POSTGRES_PASSWORD=devpass -e POSTGRES_DB=mes_dev postgres:16-alpine
```

## 5. 「做完了」的定义（Definition of Done）

一个任务只有同时满足以下 5 条才算完成，缺一条就是没做完：

1. 有对应测试，且**先红后绿**；`dotnet test` 全绿。
2. `dotnet build` 零警告（`TreatWarningsAsErrors` 已开）。
3. 在 `docs/exec-plans/active/W<n>.md` 里把该任务勾掉，并写一句「实际耗时 / 卡在哪」。
4. 如果改动了行为，`docs/specs/` 里的验收场景同步更新（**文档与代码同 PR**）。
5. `git push` 后 CI 绿。

## 6. 给 Agent 的特别提示

- 本仓库**已有**统一返回 `ApiResult<T>` / `PagedResult<T>` / 全局异常中间件，**不要重造**，先读 `apps/api/Common/`。
- 服务器只有 **1.6G 内存、2 核**。任何让 `dotnet publish` 在服务器上跑的方案都是错的——构建只在 GitHub Actions 上做。
- 不确定就**停下来问**，不要"就地变通"。偏离计划必须先在 `docs/exec-plans/` 里记一笔再动手。
