# COMMITS.md

> 提交历史是**给面试官看的第一份作品**。它应该能讲出故事：先写测试、再实现、再重构。

## 1. 格式

```
<type>: <中文描述，不超过 50 字>

<可选正文：为什么这么改，不写"改了什么"（diff 已经说明了）>
```

## 2. type 取值（只允许这 8 个）

| type | 用于 | 例子 |
|---|---|---|
| `feat` | 新功能 | `feat: JWT 登录端点` |
| `fix` | 修 bug | `fix: 报工后 done_qty 未累加` |
| `test` | **只加/改测试**，不动实现 | `test: 登录场景 R1/R2 (红)` |
| `refactor` | 不改行为的重构 | `refactor: 抽出 IWorkOrderService` |
| `docs` | 文档 | `docs: 落地工程文档基线` |
| `chore` | 构建/依赖/配置 | `chore: 锁定 SDK 8.0.427` |
| `perf` | 性能优化 | `perf: 良率查询加复合索引，P95 320ms→85ms` |
| `ci` | 流水线 | `ci: 加 dotnet test 步骤` |

## 3. TDD 的三段式提交（本项目最重要的约定）

一个功能至少三个 commit，**顺序不能反**：

```
test: 报工事务 R5 (红)        ← 只有测试文件，跑起来是失败
feat: 报工端点含事务          ← 只有实现文件
refactor: 抽出 ReportService  ← 可选
```

**为什么必须分开**：面试官 `git log` 一眼就能看出你是不是真的 TDD。如果所有 commit 都是 `feat: xxx`，说明测试是后补的。

**允许的例外**：配置类改动（`chore`）、纯文档（`docs`）不需要测试。

## 4. 粒度

- 一个 commit 只做一件事。**如果描述里出现"和"、"顺便"，就该拆**
- 单个 commit 改动 **≤ 300 行**（生成的文件如迁移除外）
- 一个 commit 必须能独立编译通过（不许提交编译不过的中间态）

## 5. 禁止

| 禁止 | 原因 |
|---|---|
| `git commit -m "update"` / `"fix bug"` / `"。"` | 无信息量 |
| `WIP` 提交推到 main | 用分支 |
| 一个 commit 混着格式化 + 逻辑改动 | 无法 review，无法 cherry-pick |
| 提交 `bin/`、`obj/`、`node_modules/`、`.env`、`appsettings.Production.json` | 泄密 / 仓库膨胀 |
| 提交被注释掉的代码 | git 里有历史 |

## 6. 分支策略（单人项目，从简）

```
main          ← 随时可部署，CI 必须绿
feat/xxx      ← 新功能，完成后 squash 或直接 fast-forward 进来
```

- **不要求 PR**（单人项目没有 reviewer，PR 只是给自己看 diff）
- 但 **W3 之后每个 feature 用分支**，因为前端改动容易破坏后端，分支能保证 main 随时可上线
- 分支命名：`feat/jwt-auth`、`fix/report-transaction`、`docs/w1-plan`

## 7. 当前仓库的实际历史（截至 2026-12-11）

```
6003519 接入 EF Core 与 PostgreSQL      ← W1-D1 之前，还是"随手写"阶段
e0f165c 初始化
```

从 W1 开始，历史要变成上面 §3 的形态。前两条不追溯改写（保留真实起点）。

## 8. commit 前的自检

```bash
git status                    # 没有意外的未跟踪文件
git diff --stat               # 改动量合理（不是 2000 行）
dotnet build                  # 编译通过
dotnet test                   # 测试全绿
```
