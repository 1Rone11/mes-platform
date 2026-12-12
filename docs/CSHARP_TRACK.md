# CSHARP_TRACK.md · C#/.NET 专项（45h）

> 目标：简历上写「熟练掌握 C#/.NET」不被当场问穿。
> **不是读书清单**——每条知识都必须能在本项目的代码里指出落地位置，否则不写进来。
> 用法：每周挑一个专题，先读 30min，再在项目里找/写对应代码，最后自测。

## 判断「掌握」的四个标准（面试官实际在测的）

| 层次 | 面试官怎么验 | 达不到的表现 |
|---|---|---|
| 1 会用 | 让你写一段 | 写得出来但不知道为什么这么写 |
| 2 懂原理 | 「如果换成 X 会怎样」 | 只能重复教程原话 |
| 3 有取舍 | 「为什么不用 Y」 | 说「团队都用这个」 |
| 4 踩过坑 | 「遇到过什么问题」 | 说不出具体报错信息 |

本项目的每个专题都要能答到第 3、4 层。第 4 层要求你**真的踩过**——所以文档里写"我故意先写错版本，观察现象，再修"。

---

## 10 周专题安排

### W1 · 可空引用类型（nullable reference types）

**为什么现在学**：一开 `TreatWarningsAsErrors` 就会冒出几十条 `CS8618`，这是最好的学习时机——**你被迫面对每一个可空决策**。

| 要搞懂 | 落地位置 |
|---|---|
| `string?` 与 `string` 在 IL 层的区别（只是元数据特性，运行时无检查） | `apps/api/Data/Entities/*.cs` |
| `= null!` 的作用与风险（告诉编译器"我保证非空"，等于关掉保护） | 实体导航属性 |
| `required` 修饰符（C# 11）与构造函数的关系 | `WorkOrderCreateDto` |
| `?` 与 `??`、`??=`、`?.` 的区别 | Service 层取值 |
| `[NotNullWhen(true)]` 之类的流分析特性 | 若写 `TryGetValue` 风格方法时 |

**必答**：「`string` 和 `string?` 在运行时是同一个类型，那 `<Nullable>enable</Nullable>` 到底做了什么？」
→ 编译期流分析 + 元数据标注。运行时反射能读到 `NullableAttribute`，但没有任何强制检查。所以**跨程序集边界时要靠调用方也开启 nullable**。

**自测题**：
1. `public string Name { get; set; }` 在 nullable enable 下有什么问题？两种修法各有什么代价？
2. 为什么 `EF` 的导航属性常用 `= null!` 而不是 `required`？（提示：EF 通过反射赋值，`required` 会触发编译器警告要求调用方初始化）

---

### W2 · `async`/`await` 的真实机制

**为什么现在学**：W2 写鉴权、W3 写 CRUD，全是异步 I/O。这里是 .NET 面试最高频的一题。

| 要搞懂 | 落地位置 |
|---|---|
| 状态机（编译器把 `async` 方法改写成 `AsyncStateMachine`） | 反编译 `WorkOrderService.GetAsync` 看一眼 |
| `SynchronizationContext` 与 `ConfigureAwait(false)` | 类库层加 `ConfigureAwait(false)`，Web 层不需要 |
| `ValueTask` vs `Task`（何时省一次分配） | 缓存命中场景 |
| 线程池饥饿（同步阻塞 async 代码的后果） | 写一个 demo：`.Result` 100 次 vs `await` 100 次，压测 QPS |
| `CancellationToken` 的传播链路 | 端点 → Service → EF，用 `HttpContext.RequestAborted` |

**必答**：「`async` 方法里如果没有 `await`，会怎样？」
→ 编译器警告 `CS1998`，方法**同步执行**（状态机不会真正让出），调用方 `await` 它时只是拿到已完成 Task。等于白写。

**动手实验**（这个是第 4 层素材）：
```
写两个端点：/sync-blocking（内部用 .Result）、/async-proper
用 wrk 各打 200 并发 30 秒，记录 QPS 与 P99
预期：sync-blocking 的 QPS 显著更低，且 P99 抖动大
把两组数字记进 README
```

---

### W3 · `record` / `class` / `struct` 的取舍

**为什么现在学**：你已经在用 `record ApiResult<T>`，但可能说不清为什么。

| 类型 | 值语义 | 可变性 | 适用 |
|---|---|---|---|
| `class` | 引用 | 可变 | 有身份、需继承、需共享引用 |
| `record class` | 引用 | 默认不可变（init） | **DTO、消息、配置**——按值比较 |
| `record struct` | 值 | 可变或 readonly | 小数据（≤16 字节）、高频创建 |
| `readonly struct` | 值 | 不可变 | 坐标、金额这类值对象 |

**必答**：「`record` 和 `class` 的 `==` 有什么不同？为什么 DTO 用 `record`？」
→ `record` 生成基于值的 `Equals`/`GetHashCode`/`==`；`class` 是引用比较。DTO 用 record 的好处：日志/断言里比较内容而非引用、`with` 表达式改字段、天然 thread-safe。

**易错**：`record` 里的 `List<T>` 成员仍是引用——`with` 复制后两个对象共享同一个 list。要用 `ImmutableArray` 或 `IReadOnlyList` + 构造时复制。

---

### W4 · EF Core 变更追踪与事务

**为什么现在学**：W4 报工事务是本项目**最核心的技术考点**，也是最能讲出深度的地方。

| 要搞懂 | 落地位置 |
|---|---|
| 五种状态：`Added/Unchanged/Modified/Deleted/Detached` | `ChangeTracker.DebugView.LongView` 打印一次看 |
| `AsNoTracking()` 什么时候用、什么时候**不能**用 | 查询用，更新前拿实体不能用 |
| 显式事务：`BeginTransactionAsync` + `CommitAsync` | `WorkReportService.ReportAsync` |
| `SaveChanges` 的隐式事务边界（一次 `SaveChanges` = 一个事务） | 为什么"两次 SaveChanges"不是原子的 |
| `ExecuteUpdateAsync`（EF 7+，绕过追踪，一条 SQL） | 累加 `done_qty` 的优化版 |
| 乐观锁：`IsConcurrencyToken` + `DbUpdateConcurrencyException` | `WorkOrder.Version` |
| 悲观锁：`FromSqlRaw("SELECT ... FOR UPDATE")` | 高冲突场景 |

**必答**：「你的事务是怎么保证原子性的？」
→ 标准答法（不许说"用了事务"就完）：
1. 两层：EF 的 `SaveChanges` 自带隐式事务；跨多次操作时用 `BeginTransactionAsync` 显式包住。
2. 隔离级别：PostgreSQL 默认 `Read Committed`，本项目不加高（因为用行锁/乐观锁解决冲突，不靠隔离级别）。
3. **验证方式**：测试里在两次写之间注入异常，断言 DB 里两条记录都没落——这才是"证明"而不是"声称"。

**动手实验**（第 4 层素材，W4/W5 做）：
```
先写错误版本：SaveChanges(写明细) → SaveChanges(累加 done_qty)
在两者之间抛异常 → 发现库里有明细但 done_qty 没变
截图存档 → 改成 BeginTransaction → 再跑一次 → 干净回滚
```

---

### W5 · 并发与锁

| 要搞懂 | 落地位置 |
|---|---|
| 丢失更新（lost update）的产生条件 | 两个 `SELECT` 都读到 `done_qty=100`，都写成 200 |
| 乐观锁的实现与 ABA 问题 | `version` 自增；ABA 在本场景不成立（version 单调） |
| 悲观锁（`FOR UPDATE`）与死锁 | 按固定顺序加锁避免死锁 |
| PostgreSQL 的 MVCC：为什么 `FOR UPDATE` 能阻塞 | 读不阻塞写，但 `FOR UPDATE` 会在行上加锁 |
| 重试策略（`EnableRetryOnFailure` vs 手写重试） | Npgsql 的执行策略 |

**必答**：「乐观锁和悲观锁你怎么选？」
→ 冲突率低 → 乐观锁（无锁开销，失败重试）；冲突率高 → 悲观锁（避免大量重试）。
本项目报工是"多人对同一工单"，冲突率中等，**两种都要实现并用压测数字对比**——这比背结论强得多。

**实验数字要进 README**：
```
并发 50，各报工 1 次，工单 plan_qty=1000
无锁：     期望 done_qty=50，实际 XX（丢更新）
乐观锁：   成功 XX 次，冲突 XX 次，总耗时 XXXms
悲观锁：   成功 50 次，总耗时 XXXms
```

---

### W6 · LINQ 与查询翻译

**为什么现在学**：W6 良率聚合是纯 LINQ 表达力问题。

| 要搞懂 | 落地位置 |
|---|---|
| 表达式树 vs 委托（`IQueryable` 与 `IEnumerable` 的分界） | 一旦 `.AsEnumerable()` 就变成内存计算 |
| 哪些写法翻译不了（自定义方法、部分 `string` 操作） | 看 `ToQueryString()` 输出 |
| `GroupBy` + `Sum` 在 SQL 里的形态 | 良率查询 |
| 客户端评估（EF 3.0+ 默认抛异常，不再静默降级） | 遇到 `InvalidOperationException` 时 |
| N+1 查询与 `Include` / 投影 | 用投影（`Select`）而不是 `Include` 取部分字段 |

**必答**：「怎么知道 LINQ 最终生成了什么 SQL？」
→ `query.ToQueryString()`（EF 提供）或开 `LogTo`。**面试时能说出这个方法名，可信度远高于"我知道它翻译成 SQL"**。

**动手**：良率查询写三个版本（实时 GroupBy / 预聚合字段 / 物化视图），都用 `ToQueryString()` 打出 SQL，对比执行计划（`EXPLAIN ANALYZE`）。

---

### W7 · 依赖注入的生命周期与陷阱

**为什么现在学**：你已经在用（`ISingletonProbe/IScopedProbe/ITransientProbe` 三个探针），但要能讲透。

| 要搞懂 | 落地位置 |
|---|---|
| Singleton / Scoped / Transient 的创建时机 | 三个探针端点，连续请求两次看 instance id |
| ** captive dependency**（Singleton 持有 Scoped） | 故意写一个，看它跑多久才炸 |
| `DbContext` 为什么必须 Scoped | 非线程安全 + 变更追踪会累积 |
| `IServiceScopeFactory` 在后台任务里的用法 | `BackgroundService` 里不能直接注入 Scoped |
| `IOptions` vs `IOptionsSnapshot` vs `IOptionsMonitor` | `JwtOptions` 用哪个（配置不热更新→`IOptions`） |

**必答**：「Singleton 服务里注入了一个 Scoped 服务，会发生什么？」
→ 默认 scope 校验（`ValidateScopes`，Development 下开启）会直接抛 `InvalidOperationException: Cannot consume scoped service from singleton`。生产环境默认不校验的话，会拿到一个**永不释放的 Scoped 实例**（相当于事实上的 Singleton），且 DbContext 会被多线程共享 → 随机崩。

**动手**：把现有三个探针端点的输出记录下来（instance id 是否变化），写成表格放 README。

---

### W8 · 配置、日志、可观测性

| 要搞懂 | 落地位置 |
|---|---|
| 配置优先级（appsettings → 环境变量 → 命令行） | `ASPNETCORE_ENVIRONMENT` 的作用 |
| `__` 双下划线映射嵌套配置 | `ConnectionStrings__MesDb` |
| 结构化日志与 `ILogger<T>` 的作用域 | `_logger.BeginScope` 加 traceId |
| `Activity`/`DiagnosticSource`（.NET 内置分布式追踪） | 一次请求的 span |
| 健康检查（`AddHealthChecks`） | `/health` 端点 + docker healthcheck |

**必答**：「线上报错你怎么定位？」
→ 需要能说出完整链路：错误码 → traceId → 结构化日志里按 traceId 过滤 → 定位到具体 SQL → `EXPLAIN ANALYZE`。**说不出 traceId 这一环就是没做过线上**。

---

### W9 · 网络编程（TCP/Socket）

| 要搞懂 | 落地位置 |
|---|---|
| `TcpListener` / `NetworkStream` 的基本用法 | 模拟设备服务端 |
| 粘包/拆包与长度前缀协议 | 自定义帧格式 |
| `Span<byte>` / `Memory<byte>` 减少拷贝 | 解析帧时 |
| 心跳与超时 | 设备离线检测 |

**必答**：「TCP 为什么会有粘包？」
→ TCP 是**字节流**不是消息流，没有消息边界。应用层必须自己定界（长度前缀 / 分隔符 / 固定长度）。

---

### W10 · 数据库可移植性

| 要搞懂 | 落地位置 |
|---|---|
| PG 与 SQL Server 的类型差异（`timestamptz` / `jsonb` / `serial` / `ON CONFLICT`） | 迁移脚本 |
| EF 的 provider 差异（`UseNpgsql` vs `UseSqlServer`） | 切换一行 |
| 大小写敏感性（PG 的 quoted identifier） | 显式映射的价值（ADR-0002） |
| 事务隔离级别默认值差异（PG `Read Committed` / SQL Server `Read Committed` 但锁行为不同） | 记录差异 |

**产出**：`docs/decisions/0005-pg-to-sqlserver.md`，列出**至少 3 个真实差异**和你选的兼容策略。

---

## 每日 10 分钟微习惯（不占专题时间）

| 动作 | 目的 |
|---|---|
| 读一段 EF 生成的 SQL（`ToQueryString()`） | 保持对"ORM 在干什么"的敏感 |
| 看一条 `docker logs mes-api` | 熟悉运行时噪音，异常时才不慌 |
| 抄一个不认识的 MES/上位机 JD 名词进 `glossary.md` | 业务词汇量是制造业岗位的隐性门槛 |

---

## 总纲 §4.1 五道自测题的现状（对账）

原总纲基于「Admin.NET + Furion + SqlSugar」出题。底座换成自建后：

| 原题 | 状态 | 处理 |
|---|---|---|
| 1. 说出 Furion 的启动流程 | ❌ **失效** | 不用 Furion。改为：说出 `Program.cs` 里中间件顺序，以及 `UseAuthentication`/`UseAuthorization` 顺序颠倒会怎样 |
| 2. SqlSugar 与 EF Core 的差异 | ⚠️ **改写** | 保留对比价值，但改为「你为什么选 EF 不用 SqlSugar」（三句话内说清） |
| 3. 动态 API 的原理 | ❌ **失效** | 不用动态 API。改为：Controller 与 Minimal API 在鉴权上的差异 |
| 4. Admin.NET 的 53 张表怎么组织的 | ❌ **失效** | 改为：你的 6 张表为什么这样分（域前缀 `mes_`/`base_`/`sys_`） |
| 5. 代码生成器的实现 | ❌ **失效** | 改为：为什么**不**做代码生成器（Non-goals 里的理由） |

**新的 5 道必答题**（W10 前必须能脱口而出）：
1. `string` 和 `string?` 运行时有什么区别？`<Nullable>enable</Nullable>` 到底做了什么？
2. `async` 方法里没有 `await`，编译器和运行时各发生什么？
3. 你的报工事务怎么保证原子性？**怎么证明**它真的原子？
4. 乐观锁和悲观锁你怎么选的？冲突率多高时该换？
5. Singleton 注入 Scoped 会发生什么？为什么 DbContext 必须 Scoped？

---

## 学习资源（每个专题只留一个，避免选择瘫痪）

| 专题 | 资源 |
|---|---|
| 可空引用 | 微软官方文档 "Nullable reference types"（不是博客） |
| async/await | Stephen Cleary《Async in C# 5.0》前 6 章（免费在线） |
| record/struct | C# 语言规范对应章节 + 自己反编译看生成代码 |
| EF Core | 官方文档 "Querying"/"Saving data"/"Transactions" 三节 |
| 并发 | PostgreSQL 官方文档第 13 章 "Concurrency Control"（比任何博客都准） |
| LINQ | `ToQueryString()` 自测 + 官方 "EF Core query translation" |
| DI | 官方文档 "Dependency injection in ASP.NET Core" 的 lifetime 一节 |
| 可观测性 | 官方 "Logging in .NET" + `Activity` 文档 |
| TCP | 《TCP/IP 详解 卷1》第 17–18 章（只看这两章） |
| 可移植性 | EF provider 文档 + 自己做迁移 |

> **禁止**看"XX 天精通 .NET"类教程。你的学习素材就是**本项目的代码 + 官方文档**，遇到不懂的先问 Agent，再去官方文档验证。
