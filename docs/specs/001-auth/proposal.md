# proposal.md · 001-auth

## Why（为什么现在做）

当前 `mes-api` 的接口**完全无鉴权**：任何人访问 `https://luziii.online/mes-api/api/v1/work-orders` 都能拿到全部工单，也能直接 POST 造数据。
这是三类问题：

1. **安全**：公网可写=任何人都能清空你的作品集数据库。
2. **产品**：没有"谁报的工"就没有良率归因，主路径第 2 步（工人报工）无法成立。
3. **面试**：JWT + RBAC 是苏州 .NET 岗 JD 里最高频的两个词，没有它连门槛题都答不上。

## What（做什么）

| 编号 | 能力 | 边界 |
|---|---|---|
| A1 | 账号密码登录，签发 JWT（access + refresh） | 只支持用户名密码，不做短信/微信/OAuth |
| A2 | 三个角色：`admin` / `supervisor` / `operator` | 角色写死在种子数据，不做角色管理界面 |
| A3 | 基于策略的接口授权 | 用 `[Authorize(Policy="workorder:write")]`，不用自定义中间件 |
| A4 | 密码哈希存储 | `PasswordHasher<SysUser>`（PBKDF2），明文密码永不出现在日志和 DB |
| A5 | 登录失败限流 | 同 IP 每分钟 5 次，超限返回 429 |

## Out of scope（这次不做）

- 刷新令牌轮换（refresh rotation）—— 只做"refresh 能换新 access"，不做 reuse detection
- 找回密码 / 邮箱验证
- 多因素认证
- 权限码管理界面（权限码写死在常量类里）
- 第三方登录
- 细粒度数据权限（"只能看自己车间的工单"）→ **W4 再做**，本期只做角色级

## 验收锚点

见 `spec.md`。本提案通过的标准是：`spec.md` 里每条 `Given/When/Then` 都能被一条 `dotnet test` 或一条 `curl` 判定真假。

## 预估

| 项 | 工时 |
|---|---|
| 实体 + 迁移（`sys_user` 表、种子数据） | 2h |
| JWT 签发/校验 + 配置 | 3h |
| 登录/刷新端点 + 校验 | 3h |
| 策略授权 + 3 个角色的权限码映射 | 2.5h |
| 限流 | 1h |
| 测试（4 个集成 + 2 个单元） | 3h |
| **合计** | **14.5h**（约 4 个工作日，跨 W1-D4 与 W2-D1） |
