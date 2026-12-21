# spec.md · 001-auth

> **本文档是最关键的一份。** 每条需求必须是 `Given/When/Then`，且标注**用什么判定**。
> 判定不了的（"要安全"、"性能要好"）一律不写进来。

## 判定方式约定

- `[IT]` = 集成测试，位于 `tests/MesApi.IntegrationTests/Auth/*.cs`，用 Testcontainers 起真 PG
- `[UT]` = 单元测试，位于 `tests/MesApi.UnitTests/`
- `[CURL]` = 手工命令，写在 `docs/ops/RUNBOOK.md` 里可直接复制

---

## R1 · 登录成功

**Given** 数据库中已存在 `admin` / `Admin@12345` 的启用账号
**When** `POST /api/v1/auth/login` body `{"account":"admin","password":"Admin@12345"}`
**Then**

- HTTP `200`
- 响应体符合 `ApiResult<LoginResult>`：`code=0`，`data.accessToken` 非空，`data.refreshToken` 非空，`data.expiresIn` 为 `3600`
- `data.user.role == "admin"`
- 响应体**不含** `password_hash` 任何形式

**判定**：`[IT] Login_WithValidCredentials_Returns200AndTokens`

---

## R2 · 密码错误

**Given** 同上账号
**When** 密码改为 `wrong-password`
**Then**

- HTTP `401`
- `code == 40101`（`ErrorCodes.InvalidCredentials`）
- 响应体**不透露**"用户不存在"与"密码错误"的区别（两种情况返回同一 code 与同一 message）

1. 两种情况（账号不存在 / 密码错）返回**完全相同的** `code` 与 `message`

**判定**：`[IT] Login_WithWrongPassword_Returns401_AndSameMessageAsUnknownUser`

---

## R3 · 账号停用

**Given** 账号 `is_active = false`
**When** 用正确密码登录
**Then** HTTP `403`，`code == 40301`（`ErrorCodes.AccountDisabled`）

**判定**：`[IT] Login_WithDisabledAccount_Returns403`

---

## R4 · 无令牌访问受保护接口

**Given** 不携带任何 `Authorization` 头
**When** `GET /api/v1/work-orders`
**Then** HTTP `401`，响应体为 `ApiResult` 结构（**不是** ASP.NET 默认的空 body）

**判定**：`[IT] GetWorkOrders_WithoutToken_Returns401WithApiResultBody`

> 注意：这要求配置 JWT 的 `OnChallenge` 事件改写默认响应。默认行为会返回空 body，前端解析会炸。

---

## R5 · 有效令牌访问

**Given** 用 R1 拿到的 `accessToken`
**When** `GET /api/v1/work-orders` 带 `Authorization: Bearer <token>`
**Then** HTTP `200`，`code == 0`，`data.items` 是数组

**判定**：`[IT] GetWorkOrders_WithValidToken_Returns200`

---

## R6 · 角色越权（核心考点）

**Given** 用 `operator` 账号登录拿到的 token
**When** `POST /api/v1/work-orders` 建工单
**Then**

- HTTP **`403`**（不是 401 —— 身份是有效的，只是没权限）
- `code == 40302`（`ErrorCodes.Forbidden`）

**判定**：`[IT] CreateWorkOrder_AsOperator_Returns403`

---

## R7 · 令牌过期

**Given** 一个 `exp` 已过期的 access token（测试里用 `expiresIn=0` 或手工构造）
**When** 访问受保护接口
**Then** HTTP `401`，`code == 40102`（`ErrorCodes.TokenExpired`）

**判定**：`[IT] ExpiredToken_Returns401WithTokenExpiredCode`

> 前端据此区分"该刷新"与"该重新登录"。若统一返回 401 不区分，前端只能无脑跳登录页。

---

## R8 · 刷新令牌

**Given** 一个有效 `refreshToken`
**When** `POST /api/v1/auth/refresh` body `{"refreshToken":"..."}`
**Then** HTTP `200`，返回**新的** `accessToken`（与旧的不同），`refreshToken` 保持可用

**判定**：`[IT] Refresh_WithValidToken_ReturnsNewAccessToken`

---

## R9 · 无效刷新令牌

**Given** 伪造/篡改的 refreshToken
**When** 同上
**Then** HTTP `401`，`code == 40103`（`ErrorCodes.InvalidRefreshToken`）

**判定**：`[IT] Refresh_WithTamperedToken_Returns401`

---

## R10 · 登录限流

**Given** 同一 IP 在 60 秒内已失败 5 次
**When** 第 6 次登录（无论密码对错）
**Then** HTTP `429`，响应头含 `Retry-After`

**判定**：`[IT] Login_SixthAttemptWithinMinute_Returns429`

---

## R11 · 密码哈希强度

**Given** 任意创建的用户
**Then** 数据库 `sys_user.password_hash` 列的值

- 不以明文形式包含原密码
- 以 `AQAAAA` 开头（`PasswordHasher` v3 格式的 Base64 前缀，PBKDF2-HMAC-SHA512 / 100k 迭代）

**判定**：`[UT] PasswordHasher_ProducesPbkdf2Format`（不连库，直接单测 hasher）

---

## R12 · 令牌载荷内容

**Given** 一个签发的 access token
**Then** 解码 payload 后：

- 含 `sub`（用户 id）、`name`（账号）、`role`（角色）、`exp`、`iat`
- **不含**任何密码相关字段、不含手机号/邮箱等 PII

**判定**：`[UT] Token_ContainsExpectedClaims_AndNoPii`

---

## 未覆盖（明确写出来，避免误以为漏了）

| 场景                   | 为什么没写                                                                    |
| ---------------------- | ----------------------------------------------------------------------------- |
| 刷新令牌轮换与重放检测 | 本版 refresh 长期有效，靠 DB 里一张 `sys_refresh_token` 表可随时吊销（W2 补） |
| 并发登录同一账号       | 无状态 JWT 天然支持，不需要额外规则                                           |
| CSRF                   | 用 Bearer Token 而非 Cookie，CSRF 不适用                                      |
| 密码复杂度校验         | 只在**创建用户**时校验（≥8 位含大小写数字），登录时不校验                     |
