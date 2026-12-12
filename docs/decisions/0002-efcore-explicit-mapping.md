# ADR-0002 · EF Core 用 Fluent API 显式映射，不用约定推断

- 状态：已采纳
- 日期：2026-12-11
- 决策者：本人

## 背景

`MesDbContext.cs` 目前是**手工写的显式映射**：每个实体 `ToTable("base_line")`、每个属性 `HasColumnName("code")`、每个索引 `HasIndex(..., "base_line_code_key")`。
这段代码的注释显示它最初是从现有数据库 scaffold 出来的（`partial class`、`HasName("base_line_pkey")` 这些是 `dotnet ef dbcontext scaffold` 的典型产物）。

问题：新增实体时，是继续手写显式映射，还是改用 EF 的约定（`DbSet<WorkOrder>` 自动映射到 `WorkOrders` 表）+ 命名策略插件？

## 备选方案

| 方案 | 优点 | 缺点 |
|---|---|---|
| **A. 继续显式 Fluent API（选）** | 数据库命名与 C# 命名解耦；一眼看出真实表名列名；迁移 diff 可控 | 每个新实体要写 20–40 行样板 |
| B. 约定 + `UseSnakeCaseNamingConvention()` | 新实体零配置 | 引入第三方包 `EFCore.NamingConventions`；索引名/约束名仍要手写；遇到特例（`order_no` vs `OrderNo`）仍要覆盖 |
| C. 完全靠约定（PascalCase 表名） | 最简单 | PostgreSQL 里大小写表名要加双引号，任何手写 SQL 都变噩梦 |

## 决策

选 **A**。所有表名、列名、索引名、约束名在 `OnModelCreating` 里显式声明。

## 理由

1. **这个项目的数据库不是 EF 专属的**：W10 要做 PG → SQL Server 迁移，W8 要写备份恢复脚本，日常调试要直接 `psql` 查数据。表名如果是 `"WorkOrders"`（带引号），每次手写 SQL 都要记得加引号，出错概率极高。
2. **显式映射是"能讲清楚"的前提**：面试问「实体怎么映射到表」，答案是「我逐个写了 `ToTable` 和 `HasColumnName`，因为我需要控制物理命名」——这比「EF 自动做的」有信息量。
3. **样板成本可接受**：本项目只 6 个实体，总共约 200 行映射代码。

## 后果

**正面**
- 数据库可被任何工具直接访问（psql / DBeaver / 备份脚本），无需关心大小写
- 迁移文件 diff 稳定，不会因为改了 C# 属性名就产生"重命名列"的破坏性迁移
- 能精确控制索引名，与手工 SQL 建的表完全兼容（W5 会先用 SQL 建表练 DDL）

**负面（已接受）**
- 新增实体时，`OnModelCreating` 会持续变长。若超过 300 行，再考虑拆成 `IEntityTypeConfiguration<T>` 分文件（这是重构，不改决策）

**禁止事项**
- 禁止在实体上加 `[Table]` / `[Column]` 特性做映射（特性散落各处，无法集中审查）
- 禁止混用：一个实体要么全在 `OnModelCreating`，要么全用特性，不许一半一半

## 相关

- `ARCHITECTURE.md` §3「实体映射」
- `docs/product/glossary.md` §命名约定
