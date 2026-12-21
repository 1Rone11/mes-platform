# ARCHITECTURE.md

> 本文只回答一个问题：**代码放在哪一层，依赖只能往哪个方向走。**
> 每条约束都必须有 linter 或结构测试兜底——写在这里但没强制的，等于没写。

## 1. 分层（自上而下，依赖只能↓）

```
L4  Transport     apps/api/Endpoints/*.cs      Minimal API 端点
                  apps/api/Controllers/*.cs    MVC 控制器
                  ── 只做：收请求 → 调 Service → 包 ApiResult
                  ── 禁止：写业务判断、直接碰 DbContext

L3  Application   apps/api/Services/*.cs       业务逻辑、事务边界
                  ── 拥有 DbContext 的使用权
                  ── 禁止：引用 Microsoft.AspNetCore.Http（不许碰 HttpContext）

L2  Domain        apps/api/Data/Entities/*.cs  实体
                  apps/api/Contracts/*.cs      DTO（出入参）
                  ── 纯 POCO，无行为、无框架特性（特性只允许 DataAnnotations）

L1  Infrastructure apps/api/Data/MesDbContext.cs
                  apps/api/Common/*.cs         中间件、异常、统一返回
                  ── 被上层引用，不引用上层

L0  Config        apps/api/Options/*.cs, appsettings*.json
                  ── 强类型配置，env 变量覆盖
```

## 2. 依赖方向（红线，用测试强制）

| 规则                                         | 违反示例                                   | 强制手段                           |
| -------------------------------------------- | ------------------------------------------ | ---------------------------------- |
| `Data` 不得引用 `Services` / `Endpoints`     | 实体里出现 `IWorkOrderService`             | `ArchTests.LayeringTests`（见 §4） |
| `Services` 不得引用 `Microsoft.AspNetCore.*` | Service 里 `HttpContext.User` 取用户       | 同上 + code review                 |
| `Endpoints` 不得直接 `new` 一个 `DbContext`  | 端点里 `using var db = new MesDbContext()` | 同上                               |
| `Contracts` 不得引用 `Data.Entities`         | `WorkOrderDto` 里嵌 `WorkOrder` 实体       | 同上                               |

**当前状态（2026-12-11）**：`Data/Entities` 与 `Contracts` 已分离

已知违规：无。（原 WorkOrdersController 直连 DbContext 已于 W1-D2 修掉，架构测试第 3 条兜底）

## 3. 关键机制位置（改功能前先看这里）

| 机制         | 文件                                             | 说明                                                    |
| ------------ | ------------------------------------------------ | ------------------------------------------------------- |
| 统一返回外壳 | `apps/api/Common/ApiResult.cs`                   | `{code, message, data}`，code=0 成功                    |
| 分页         | `apps/api/Common/PagedResult.cs`                 | `{total, page, pageSize, items}`                        |
| 全局异常     | `apps/api/Common/ExceptionHandlingMiddleware.cs` | 最外层，捕获后转 `ApiResult.Fail`                       |
| 错误码       | `apps/api/Common/ErrorCodes.cs`                  | 业务码与 HTTP 状态码**各管一层**                        |
| 请求计时     | `apps/api/Common/RequestTimingMiddleware.cs`     | 记录耗时，W3 接结构化日志                               |
| 中间件顺序   | `apps/api/Program.cs`                            | 自上而下"进入"，自下而上"返回"。异常必须最外层          |
| 实体映射     | `apps/api/Data/MesDbContext.cs`                  | Fluent API 显式命名（表名/列名/索引），**不用约定推断** |

## 4. 约束如何被强制

### 4.1 结构测试（`tests/MesApi.UnitTests/`）

```csharp
// 骨架，W1-D3 落地。用 NetArchTest.Rules
[Fact]
public void Data_不应引用_Services()
{
    var result = Types.InAssembly(typeof(MesDbContext).Assembly)
        .That().ResideInNamespace("MesApi.Data")
        .ShouldNot().HaveDependencyOn("MesApi.Services")
        .GetResult();
    Assert.True(result.IsSuccessful, Format(result));
}
```

规则清单（每条一个 `[Fact]`）：

1. `MesApi.Data.*` 不依赖 `MesApi.Services.*`
2. `MesApi.Services.*` 不依赖 `Microsoft.AspNetCore.Http`
3. `MesApi.Contracts.*` 不依赖 `MesApi.Data.Entities`
4. 所有 `*Service` 类必须以接口注入（构造参数无具体类）

### 4.2 编译期强制

`Directory.Build.props` 全局开启：

```xml
<TreatWarningsAsErrors>true</TreatWarningsAsErrors>
<Nullable>enable</Nullable>
<AnalysisLevel>latest-recommended</AnalysisLevel>
<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
```

**后果**：任何 `CS8618`（非空属性未初始化）、未使用 `await`、可空性警告都会让构建失败。这是刻意的——警告在这里是错误。

## 5. 运行时结构（线上实际形态，非设计稿）

```
Internet
  │  https://luziii.online
  ▼
Nginx (宿主，非容器)  ── /mes/       → /var/www/mes-web  (静态 dist)
  │                  ── /mes-api/   → 127.0.0.1:5005    (proxy_pass)
  ▼
docker network: web (external)
  ├─ mes-api   mcr.microsoft.com/dotnet/aspnet:8.0  entrypoint: dotnet MesApi.dll
  │            挂载 ./current:/app:ro   ← current 是指向 releases/<sha> 的软链
  └─ mes-pg    postgres:16-alpine  仅绑 127.0.0.1:5433（不暴露公网）
```

**为什么容器只挂载不打包镜像**：服务器 1.6G 内存拉 ghcr 镜像实测 4 分钟没下完一层；scp 传 5MB 产物只要 1.06s。构建在 Actions，服务器只负责切换软链。

## 6. 明确不做（Non-goals，防止 Agent 自作主张）

见 `docs/product/PRODUCT.md` §4。摘要：不做多租户、不做代码生成器、不做审批流、不做支付、不做微服务、不引入 MediatR/AutoMapper/MassTransit。

**技术栈锁定**（换任何一项都要先写 ADR）：

- .NET 8 / ASP.NET Core 8
- EF Core 8 + Npgsql 8（**不用 SqlSugar**，Admin.NET 用它是历史原因）
- PostgreSQL 16
- xUnit + Testcontainers（测试）
- FluentValidation（校验，W2 引入）
- Vue 3.5 + Element Plus 2.13 + Pinia 3 + vue-router 5 + ECharts 6 + axios（前端，对齐 Admin.NET）
