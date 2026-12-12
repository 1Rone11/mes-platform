# ADR-0001 · 采用 monorepo（而非前后端分仓）

- 状态：已采纳
- 日期：2026-12-11
- 决策者：本人

## 背景

项目起点是 `mes-api` 单仓（后端，2 个 commit，773 行），前端尚未开始（W3 起）。
需要决定：前后端放同一仓库，还是 `mes-api` + `mes-web` 两个仓库。

## 备选方案

| 方案 | 优点 | 缺点 |
|---|---|---|
| **A. monorepo（选）** | 一次 commit 同时改前后端；单 CI 配置；跨栈重构无跨仓 PR | 仓库变大；CI 要加 `paths` 过滤 |
| B. 前后端分仓 | 各自独立 CI、独立版本号 | 「端到端交付」的证据链断裂：`apps/api` 改了 DTO，前端必须另提一个 commit，看历史看不出关联 |
| C. 后端留 mes-api，前端放其子目录 | 迁移成本最低 | 目录语义混乱，`apps/` 结构无法统一 |

## 决策

选 **A**。仓库改名 `mes-platform`，结构：

```
apps/api    后端
apps/web    前端
tests/      测试（三个项目）
docs/       文档
```

## 理由

1. **面试信号**：本项目的核心卖点是「能独立负责一条产品线的前后端」。monorepo 的 commit 历史能**直接证明**这件事——一条 commit 同时动 `apps/api/Services/WorkOrderService.cs` 和 `apps/web/src/views/workorder/index.vue`，比简历上一万句「熟悉前后端协作」有力。
2. **迁移成本当前最低**：`.git` 只有 356K、2 个 commit。现在迁 15 分钟，10 周后迁需半天以上且可能丢 blame。
3. **CI 成本为 0**：私有仓库 Actions 免费 2000 min/月，本项目 10 周估算约 300min。用 `paths:` 过滤即可让前端改动不触发后端构建。

## 后果

**正面**
- 原子 commit、单一 issue/PR 流、单一 README 讲完整架构
- 前后端共享 `docs/` 与 spec（一份 spec 同时约束两侧）

**负面（已接受）**
- 需要维护 `paths` 过滤，否则前端小改也跑后端 CI
- `dotnet build` 在根目录会连带测试项目，本地编译变慢约 5s（可接受）

**需要遵守的约定**
- CI 必须用 `paths-ignore`/`paths` 分流，不允许无条件全量跑
- 前端产物 `apps/web/dist` 不进 git（`.gitignore`）

## 相关

- ADR-0002（EF Core 显式映射）
- `docs/exec-plans/active/W1.md` D1 任务 1.3–1.12
