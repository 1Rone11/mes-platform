# mes-platform

制造业 MES 最小可行系统 · 后端 .NET 8 + PostgreSQL · 前端 Vue 3 + Element Plus

**线上**：https://luziii.online/mes/
**账号**：`admin` / `Admin@12345`（演示用，无敏感数据）

---

## 这是什么

一条完整的制造业生产执行闭环：

```
车间主任建工单（产品 / 产线 / 计划数量）
        ↓
工人报工（报工数 = 良品数 + 不良数）
        ↓
实时良率看板（按车间 / 按产线 / 按天）
```

不是 demo，是真的在公网服务器上跑、有 CI/CD、有数据库备份、有并发压测数据的一套系统。
规模刻意控制在最小：**6 张表、约 3300 行后端代码**，但每个环节都做完整。

## 为什么做这个

我是苏州的全栈开发方向，4.5 年 Vue 前端经验，需要补齐一块**可验证的后端与工程能力**：

- 能独立交付一条产品线的前后端（不只是"会写接口"）
- 有自己的 CI/CD、监控、备份恢复，不是"本地能跑"
- 有制造业业务语义（工单/报工/良率），不是又一个 TODO 或博客系统

所以这个项目的取舍是：**功能砍到最少，工程质量拉到最实**。

## 架构

```
                    ┌─────────────────────────────────────────┐
  浏览器             │  阿里云 ECS  2C / 1.6G                   │
    │               │                                          │
    │  HTTPS        │  ┌────────────┐                          │
    ▼               │  │   Nginx    │  /mes/      → 静态文件    │
 ┌──────┐           │  │            │  /mes-api/  → 反代       │
 │ 客户端│ ─────────▶│  └─────┬──────┘                          │
 └──────┘           │        │ docker network: web             │
                    │        ▼                                 │
                    │  ┌────────────┐      ┌──────────────┐    │
                    │  │  mes-api   │─────▶│   mes-pg     │    │
                    │  │ ASP.NET 8  │      │ postgres:16  │    │
                    │  │  :5005     │      │  127.0.0.1   │    │
                    │  │ mem 320m   │      │  mem 200m    │    │
                    │  └────────────┘      └──────────────┘    │
                    │  挂载 current:ro     ./db/pgdata        │
                    └─────────────────────────────────────────┘
```

**后端分层**（依赖严格单向，有架构测试强制）：

```
Endpoints / Controllers      ← 只做 HTTP 契约与鉴权
        ↓
Services                     ← 业务规则、事务边界
        ↓
Data (DbContext + Entities)  ← 只管映射，不含业务
        ↑
Common / Contracts           ← 被所有层引用，不引用任何层
```

## 技术选型与理由

| 选择 | 为什么不是替代方案 |
|---|---|
| **.NET 8 + 原生 ASP.NET Core** | 不用 Furion 这类全家桶框架。面试问"框架帮你做了什么"时，自己搭过才有答案 |
| **EF Core + Npgsql** | 不用 SqlSugar。EF 在苏州 .NET 岗 JD 中出现频率更高，且 `ToQueryString()` 让 SQL 可观察 |
| **PostgreSQL 16** | 不用 SQL Server（授权成本）。且 PG 的 MVCC + `FOR UPDATE` 语义清晰，适合讲并发 |
| **Fluent API 显式映射** | 不用约定推断。数据库要能被 psql / 备份脚本直接访问，表名不能是带引号的 PascalCase（见 [ADR-0002](docs/decisions/0002-efcore-explicit-mapping.md)） |
| **xUnit + Testcontainers** | 不用 EF InMemory。事务、行锁、唯一索引在 InMemory 里全是假的，测了等于没测 |
| **Vue 3 + Element Plus** | 与既有的 4.5 年前端经验一致，不引入学习成本 |
| **Actions 构建 + scp + 软链** | 不用 Docker 镜像。服务器 1.6G 内存，拉镜像实测 4 分钟没下完一层（见 [ADR-0004](docs/decisions/0004-deploy-without-image.md)） |

## 工程实践（这部分是重点）

| 实践 | 落地证据 |
|---|---|
| **TDD** | `git log` 里 `test:` commit 在 `feat:` commit 之前，每个功能的第一个提交是失败的测试 |
| **架构约束自动化** | `tests/MesApi.ArchTests` 用 NetArchTest 断言"Data 层不依赖 Services 层"，违反则 CI 红 |
| **真数据库集成测试** | Testcontainers 起 `postgres:16-alpine`，跑真迁移，测事务回滚 |
| **CI/CD** | push 触发 build + test；手动触发部署，含健康检查与自动回滚 |
| **零停机发布** | `releases/<sha>` + `current` 软链切换，回滚一条命令 |
| **配置与密钥分离** | 密码只在服务器 `.env`（chmod 600），`.env` 永不进 git |

## 实测数字

> 这些数字都是在本项目实际环境跑出来的，不是估算。

| 指标 | 值 | 环境 |
|---|---|---|
| 发布包体积 | **5 MB**（`--self-contained false`，已删 pdb/xml） | `dotnet publish -c Release -r linux-x64` |
| 传输耗时 | **1.06 s**（≈4.8 MB/s） | scp 到阿里云 ECS |
| 部署总耗时 | **约 40 s** | 构建 25s + 传输 2s + 切换 + 健康检查 |
| 单容器内存 | `mes-api` ≈ 90 MB / `mes-pg` ≈ 60 MB | `docker stats`，均设了 mem_limit |
| 服务器可用内存 | 628 MB / 1608 MB | `free -m` |

> 良率查询 P95、并发报工失败率等数字在 W4–W6 补齐（见 [PLAN-10W](docs/exec-plans/PLAN-10W.md)）。

## 快速开始（本地）

前置：.NET 8 SDK、Docker、Node 20+

```bash
git clone git@github.com:1Rone11/mes-platform.git
cd mes-platform

# 1. 起数据库
docker compose -f docker-compose.dev.yml up -d

# 2. 建表 + 种子数据
dotnet ef database update -p apps/api

# 3. 跑后端
dotnet run --project apps/api
#    → http://localhost:5000/swagger

# 4. 跑测试
dotnet test

# 5. 前端（可选）
pnpm -C apps/web install && pnpm -C apps/web dev
#    → http://localhost:5173
```

**默认账号**：`admin` / `Admin@12345`

## 项目结构

```
apps/api/            后端（.NET 8）
  Common/            统一返回、错误码、中间件
  Contracts/         DTO
  Controllers/       MVC 控制器
  Endpoints/         Minimal API
  Data/              DbContext + 实体 + 迁移
  Options/           强类型配置
  Services/          业务逻辑
apps/web/            前端（Vue 3，W3 起）
tests/               单元 / 集成 / 架构 三个测试项目
docs/                产品、规格、计划、决策、运维
```

## 文档导航

| 想知道 | 看 |
|---|---|
| 做什么 / 不做什么 | [PRODUCT.md](docs/product/PRODUCT.md) |
| 架构约束（红线） | [ARCHITECTURE.md](ARCHITECTURE.md) |
| 10 周计划 | [PLAN-10W.md](docs/exec-plans/PLAN-10W.md) |
| 本周在做什么 | [W1.md](docs/exec-plans/active/W1.md) |
| 鉴权规格（12 条验收场景） | [spec.md](docs/specs/001-auth/spec.md) |
| 为什么这样决策 | [decisions/](docs/decisions/) |
| 怎么部署 / 怎么救火 | [RUNBOOK.md](docs/ops/RUNBOOK.md) |
| C# 知识清单 | [CSHARP_TRACK.md](docs/CSHARP_TRACK.md) |

## 已知不足（诚实清单）

| 不足 | 计划 |
|---|---|
| 尚无前端页面 | W3 |
| 报工无事务保护（当前可能丢更新） | W4–W5，且会保留"修复前后"的压测对比 |
| 无操作审计日志 | W7 |
| 单机部署，无高可用 | 本项目定位是作品集，不做集群（见 PRODUCT.md 的 Non-goals） |
| 数据权限只到角色级，未到车间级 | W7 |
| 未做压力测试基线 | W6 |

## License

个人作品集项目，代码可参考，业务数据为虚构。
