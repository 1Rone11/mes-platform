# CODE_STYLE.md

> 目的不是"统一审美"，是**让 Agent 写的代码和你想的一致，减少 review 摩擦**。
> 未被本文覆盖的情况：跟着同文件已有代码走。

## 1. 命名

| 对象 | 规则 | 反例 |
|---|---|---|
| 类/方法/属性 | `PascalCase` | `workorder_service` |
| 局部变量/参数 | `camelCase` | `WorkOrder` 当变量名 |
| 私有字段 | `_camelCase` | `m_workOrder`、`workOrder`（无下划线时看不出来） |
| 接口 | `I` + `PascalCase` | `WorkOrderService`（接口不带 I） |
| 异步方法 | 后缀 `Async` | `GetWorkOrders()` 内部 await |
| 常量 | `PascalCase`（不用 `ALL_CAPS`） | `MAX_PAGE_SIZE` |
| 布尔 | `Is`/`Has`/`Can` 前缀 | `active`、`flag` |

**DTO 命名**：`<实体><用途>Dto`，如 `WorkOrderCreateDto`、`WorkOrderListDto`、`WorkOrderUpdateDto`。禁止一个 `WorkOrderDto` 打天下。

## 2. 异步

```csharp
// ✅
public async Task<WorkOrder?> GetByIdAsync(int id, CancellationToken ct = default)
    => await _db.WorkOrders.FirstOrDefaultAsync(x => x.Id == id, ct);

// ❌ async void —— 异常无法被捕获，进程直接崩
public async void Save() { ... }

// ❌ 阻塞 —— 线程池饥饿，高并发下死锁
var result = GetByIdAsync(id).Result;
```

**规则**：
- 所有 I/O 方法必须 `async` 且接收 `CancellationToken`（端点层透传 `HttpContext.RequestAborted`）
- 禁止 `async void`（事件处理器除外，且本项目无此类场景）
- 禁止 `.Result` / `.Wait()` / `GetAwaiter().GetResult()`
- 禁止 `Task.Run` 包裹同步代码"假装异步"

## 3. 可空性

`<Nullable>enable</Nullable>` 已全局开启且 **警告即错误**。

```csharp
// 实体属性（EF 会填充）
public string OrderNo { get; set; } = null!;   // ✅ 告诉编译器"EF 会赋值"

// 可选字段
public DateTime? PlanEnd { get; set; }         // ✅ 真可选

// ❌ 不要用 "#nullable disable" 逃避
```

## 4. EF Core 用法

| 场景 | 正确 | 错误 |
|---|---|---|
| 只读查询 | `.AsNoTracking()` | 直接 `ToList()` 白吃跟踪开销 |
| 分页 | 先 `CountAsync` 再 `Skip/Take` | 全部取出后内存分页 |
| 条件拼接 | `if (x != null) q = q.Where(...)` | 拼 SQL 字符串 |
| 事务 | `await using var tx = await _db.Database.BeginTransactionAsync(ct)` | 多次 `SaveChanges` 假装原子 |
| 原生 SQL | `FromSqlRaw` + 参数化 | 字符串插值拼 SQL（注入风险 + 无法缓存计划） |
| 并发 | `IsConcurrencyToken()` + 捕获 `DbUpdateConcurrencyException` | 忽略异常 |

**禁止**：
- 在 `Endpoints`/`Controllers` 里直接用 `MesDbContext`
- 在循环里 `await SaveChangesAsync()`（N 次往返）
- `Include` 超过 3 层（说明聚合根设计有问题）

## 5. API 契约

- 所有响应（含错误）必须是 `ApiResult<T>`。**不要有的接口返回裸对象、有的返回包装**
- 错误码集中在 `ErrorCodes.cs`，禁止在业务代码里写魔法数字
- HTTP 状态码与业务 `code` **各管一层**：
  - `400` + `code=2001` 参数校验失败
  - `401` + `code=1001/1004` 未认证 / 令牌过期
  - `403` + `code=1003` 已认证但无权限
  - `404` + `code=2002` 资源不存在
  - `409` + `code=3001` 状态冲突（如已关单还要报工）
  - `429` + `code=1006` 限流
  - `500` + `code=9999` 未预期异常

## 6. 日志

```csharp
// ✅ 结构化，用占位符不用插值
_logger.LogInformation("报工成功 {WorkOrderId} {Qty} 耗时 {ElapsedMs}ms", id, qty, sw.ElapsedMilliseconds);

// ❌ 插值字符串：日志聚合系统无法按字段检索
_logger.LogInformation($"报工成功 {id}");
```

**级别约定**：`Debug` 仅本地；`Information` 业务关键节点（登录、报工、关单）；`Warning` 可恢复异常（限流触发、并发冲突重试）；`Error` 需人工介入。

## 7. 注释

- **写"为什么"，不写"做什么"**。`// 累加 done_qty` 是废话，`// 必须与明细同事务，否则崩溃会出现有明细无汇总` 才有价值
- 公开方法用 XML 注释（`///`）说明副作用与异常
- 禁止保留被注释掉的代码块（git 里有）

## 8. 测试命名

```csharp
// 模式：被测方法_场景_期望结果
[Fact] Login_WithWrongPassword_Returns401()
[Fact] Report_RollbackOnFailure_DoesNotIncreaseDoneQty()
[Fact] CreateWorkOrder_AsOperator_Returns403()
```

一个测试只断言一个行为。**测试名里不许出现 "Test1"、"ShouldWork"**。
