# design.md · 001-auth

## 1. 方案选择

### 1.1 令牌方案：JWT 无状态 vs 服务端 Session

| 方案 | 优点 | 缺点 | 结论 |
|---|---|---|---|
| **JWT（access 1h + refresh 7d）** | 无状态、天然支持多实例、前端跨域简单 | 无法即时吊销 access | ✅ 选它 |
| 服务端 Session + Cookie | 可即时吊销 | 需要 sticky session 或 Redis；跨域复杂 | ❌ 单机也没必要 |

**为什么 refresh 存 DB 而 access 不存**：access 只活 1h，吊销意义不大；refresh 活 7 天，必须有吊销能力（账号停用时要能立刻踢掉）。存 `sys_refresh_token` 表，W2 落地。

### 1.2 密码哈希：`PasswordHasher<T>` vs BCrypt

| 方案 | 结论 |
|---|---|
| **`Microsoft.AspNetCore.Identity.PasswordHasher<SysUser>`** | ✅ 零依赖，PBKDF2-HMAC-SHA512 / 100,000 迭代，`AQAAAA` 前缀可识别，自带盐 |
| BCrypt.Net-Next | 也不错，但多一个第三方包，且 Admin.NET 用的也是 PBKDF2 风格 |
| 自己写 SHA256+salt | ❌ 绝对禁止，会被面试官当场否掉 |

### 1.3 授权：策略（Policy）vs 角色（Role）

选**策略**。`[Authorize(Roles="admin")]` 写死角色名，一旦要加"车间主任也能建工单但只能建自己车间的"就得改所有特性。
策略把"谁能做什么"集中到一处：

```csharp
// 权限码常量（不是角色名）
public static class Permissions
{
    public const string WorkOrderRead   = "workorder:read";
    public const string WorkOrderWrite  = "workorder:write";
    public const string WorkReportWrite = "workreport:write";
    public const string DashboardRead   = "dashboard:read";
}
```

注册时把角色映射成权限码集合，再注册成策略。**接口只写权限码，不写角色名。**

## 2. 数据模型

```sql
CREATE TABLE sys_user (
    id            SERIAL PRIMARY KEY,
    account       VARCHAR(50)  NOT NULL UNIQUE,
    password_hash VARCHAR(200) NOT NULL,
    display_name  VARCHAR(50)  NOT NULL,
    role          VARCHAR(20)  NOT NULL,      -- admin | supervisor | operator
    workshop_id   INT          NULL,          -- supervisor/operator 归属车间
    is_active     BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT now(),
    last_login_at TIMESTAMPTZ  NULL
);
CREATE INDEX ix_sys_user_account ON sys_user (account);
```

**为什么 `role` 是字符串不是外键表**：只有 3 个固定角色，建 `sys_role` + `sys_user_role` 两张表是过度设计（那是 Admin.NET 的 53 张表思路）。用 CHECK 约束保证取值合法：

```sql
ALTER TABLE sys_user ADD CONSTRAINT ck_sys_user_role
  CHECK (role IN ('admin','supervisor','operator'));
```

## 3. 端到端流程

```
POST /auth/login
  → 查 sys_user by account
  → 不存在 / 密码错 → 同一 401 + 同一 message（防用户枚举）
  → is_active=false → 403
  → 校验 PasswordHasher.VerifyHashedPassword
  → 签发 access (1h) + refresh (7d, 存 DB)
  → 更新 last_login_at
  → 返回 {accessToken, refreshToken, expiresIn, user{id,account,displayName,role}}
```

## 4. 关键实现要点（会踩坑的地方）

| 坑 | 正确做法 |
|---|---|
| `[Authorize]` 在 Minimal API 与 Controller 上行为不同 | Controller 用 `[Authorize(Policy=...)]`；Minimal API 用 `.RequireAuthorization(...)`。**两者都要写测试** |
| 默认 401 返回空 body | 配置 `JwtBearerEvents.OnChallenge` 手写 `ApiResult.Fail` |
| 默认 403 返回空 body | 配置 `JwtBearerEvents.OnForbidden` 同上 |
| `ClaimTypes.Role` vs `"role"` | 签发时用 `JwtRegisteredClaimNames.Sub` + 自定义 `"role"`；校验时 `RoleClaimType = "role"`。混用会导致 `[Authorize(Roles=...)]` 静默失效 |
| 时钟偏移 | `TokenValidationParameters.ClockSkew = TimeSpan.FromSeconds(30)`（默认 5 分钟，测试等不起） |
| 密钥长度 | HS256 要求 ≥32 字节。密钥从 `JWT__KEY` 环境变量读，**appsettings 里只放占位符** |
| Swagger 带不上 token | 配 `AddSecurityDefinition` + `AddSecurityRequirement`，否则手工调试很痛苦 |

## 5. 依赖注入顺序（`Program.cs`）

```
AddAuthentication(JwtBearer)
  ↓
AddAuthorization(options => 注册 4 个 Policy)
  ↓
app.UseAuthentication()   ← 必须在 UseAuthorization 之前
app.UseAuthorization()
  ↓
app.MapControllers() / 端点映射
```

**顺序错的表现**：接口永远 401，且日志里没有任何鉴权错误——因为压根没解析 token。

## 6. 配置项（全部走环境变量，appsettings 只留结构）

```json
{
  "Jwt": {
    "Issuer": "mes-api",
    "Audience": "mes-web",
    "Key": "",                 // 必须由 JWT__KEY 注入，空值启动即抛异常
    "AccessTokenMinutes": 60,
    "RefreshTokenDays": 7
  }
}
```

启动时校验：`Key` 为空或长度 <32 → `throw new InvalidOperationException("JWT__KEY 未配置或过短（需≥32字节）")`。

## 7. 风险

| 风险 | 缓解 |
|---|---|
| Testcontainers 在 macOS 上首次拉镜像慢 | 提前 `docker pull postgres:16-alpine`；CI 上 GitHub runner 已有缓存 |
| `PasswordHasher` 迭代 10 万次导致测试慢 | 单次 verify 约 50–80ms，可接受；不做并行化 |
| 限流用 `AspNetCoreRateLimit` 引入第三方包 | 改用 .NET 8 内置 `AddRateLimiter`，零依赖 |
