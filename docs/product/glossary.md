# glossary.md · 业务术语表

> 作用：**同义词统一到唯一的中文名 → 表名 → 类名 → 字段名**。
> 面试时你能用左边说话，读代码时你用右边定位。禁止同义混用（比如"工单"和"订单"在本项目里不是一回事）。

## 核心域（6 个实体，这就是全部）

| 中文名 | 表名 | 实体类 | 关键字段 | 说明 |
|---|---|---|---|---|
| 工单 | `mes_work_order` | `WorkOrder` | `order_no`, `part_id`, `line_id`, `plan_qty`, `done_qty`, `status`, `version` | 生产指令。**不是销售订单** |
| 报工 | `mes_work_report` | `WorkReport` | `work_order_id`, `report_qty`, `good_qty`, `bad_qty`, `reported_by`, `reported_at` | 一条报工 = 一次产量申报 |
| 产品 | `base_part` | `BasePart` | `part_no`, `name`, `spec` | 被加工物料的编码 |
| 产线 | `base_line` | `BaseLine` | `code`, `name`, `workshop_id` | 一条流水线 |
| 车间 | `base_workshop` | `BaseWorkshop` | `code`, `name` | 车间的上级单位归属 |
| 用户 | `sys_user` | `SysUser` | `account`, `password_hash`, `display_name`, `role`, `is_active` | 登录主体 |

## 业务指标（面试必答，必须能一句话说清）

| 术语 | 公式 | 注意 |
|---|---|---|
| 良品数 `good_qty` | 报工时填的良品数 | 累计 = `SUM(good_qty)` |
| 不良数 `bad_qty` | 报工时填的不良数 | 累计 = `SUM(bad_qty)` |
| 报工数 `report_qty` | **恒等于** `good_qty + bad_qty` | 后端用检查约束或应用层校验强制，**不允许三者不一致** |
| 良率 `yield_rate` | `SUM(good_qty) / SUM(report_qty)` | **分母是报工数不是计划数**。用计划数算的是"完成率"，别混 |
| 完成率 `completion_rate` | `done_qty / plan_qty` | 与良率是两个指标，看板上分开显示 |
| 达成 | `done_qty >= plan_qty` | 不等同于"良率好"——做完了也可能全是废品 |

## 状态机（唯一的状态流转，写死在 Service 里）

```
WorkOrder.status:
  pending  ──首次报工──▶  in_progress  ──关单──▶  closed
     │                        │
     └────────主任取消────────┴──────▶  cancelled
```

**规则**：
- `closed` / `cancelled` 状态**不可再报工**（返回 409，不是 400）
- `pending → closed` 不允许跳过（必须先有报工）
- 状态流转只允许在 `WorkOrderService` 里发生，**不允许在 Controller 里改**

## 技术术语对齐（避免和业务词混）

| 词 | 在本项目里的精确含义 |
|---|---|
| 事务 | EF Core `BeginTransaction` 显式开启，**不用** `SaveChanges` 多次调用来"凑"原子性 |
| 乐观锁 | `WorkOrder.version` 字段 + EF 的 `IsConcurrencyToken()`，冲突时抛 `DbUpdateConcurrencyException` |
| 行锁 | PostgreSQL `SELECT ... FOR UPDATE`，用 `FromSqlRaw` 显式写 |
| 分页 | `PageInput{Page,PageSize}` → `PagedResult{Total,Page,PageSize,Items}`，**默认 PageSize=20，上限 100** |
| 越权 | 已登录但无权限 → **403**；未登录 → **401**。两者不可混 |

## 命名约定（写代码前必看）

- 数据库：`snake_case` 表名/列名，表前缀按域（`mes_` 业务表 / `base_` 基础数据 / `sys_` 系统表）
- C# 类：`PascalCase`；字段：`camelCase`；**实体属性不加前缀**
- 映射：`MesDbContext.OnModelCreating` 里**逐个显式写** `ToTable("mes_work_order")` + `HasColumnName("order_no")`，不依赖约定推断（原因见 ADR-0002）
- API 路径：`/api/v1/work-orders`（复数、kebab-case）
- JSON：出入参都用 `camelCase`（ASP.NET Core 默认），**不要**为了对齐数据库改

## 已废弃/易混淆说法

| 容易说错 | 应该说 |
|---|---|
| "订单" | 工单（`work order`）。订单是销售域的，本项目没有 |
| "产量" | 报工数（有良品不良之分）。"产量"说不清是否含不良 |
| "合格率" | 良率（`yield_rate`）。合格率在质检语境下有别的算法 |
| "报工记录" | 报工（`work report`）。一条记录 = 一次报工 |
| "用户组" | 角色（`role`）。本项目只有 3 个角色，不做用户组 |
