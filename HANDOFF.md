# 交付说明 · 如何把这批文档装进仓库

## 1. 现在的位置

文档生成在沙箱工作区（仓库目录不可写）：

```
/Users/zkiki/Documents/deepseek-harness/work/mes-platform-docs/
```

## 2. 装进仓库（W1-D2 任务 2.15 执行，不要现在做）

按 W1 计划，**D1 先把代码迁到 `apps/api/`**，D2 再放文档——否则文档里的路径会指向不存在的目录，你会以为自己写错了。

```bash
cd /Users/zkiki/technology/study/mes-api        # D1 结束后改名为 mes-platform

# 复制（保留目录结构）
cp -R /Users/zkiki/Documents/deepseek-harness/work/mes-platform-docs/. .

# 校验：README 里的相对链接必须全部可解析
grep -oE '\]\(([^)]+\.md)\)' README.md | sed 's/](//;s/)$//' | sort -u | while read -r p; do
  [ -e "$p" ] && echo "OK   $p" || echo "MISS $p"
done

git add -A && git commit -m "docs: 落地工程文档基线（19 份）"
```

## 3. 文件清单（19 份文档，共 2549 行；本文件不计入）

| 文件 | 行 | 作用 | 什么时候读 |
|---|---|---|---|
| `README.md` | 176 | 给面试官/陌生人的门面 | 随时 |
| `AGENTS.md` | 72 | Agent 导航 + 7 条红线 | 每次让 AI 写代码前 |
| `ARCHITECTURE.md` | 115 | 分层与依赖约束 | 加新模块前 |
| `docs/product/PRODUCT.md` | 78 | 做什么/不做什么/验收标准 | 想加功能前 |
| `docs/product/glossary.md` | 68 | 业务词→表名→字段名 | 写实体前 |
| `docs/specs/001-auth/proposal.md` | 45 | 为什么做鉴权 | 一次性 |
| `docs/specs/001-auth/spec.md` | 156 | **12 条验收场景** | **写每条测试前** |
| `docs/specs/001-auth/design.md` | 126 | 方案取舍 + 7 个坑 | 动手前 |
| `docs/exec-plans/PLAN-10W.md` | 108 | 10 周排期与出口条件 | 每周一 |
| `docs/exec-plans/active/W1.md` | 269 | **本周 67 个可执行任务** | **每天** |
| `docs/decisions/` 4 份 | 220 | 决策理由（4 个 ADR） | 被质疑时 |
| `docs/conventions/` 3 份 | 314 | 代码/测试/提交规范 | 写代码时 |
| `docs/ops/RUNBOOK.md` | 537 | 服务器配置 + 部署 + 救火 | 部署时/出事时 |
| `docs/CSHARP_TRACK.md` | 265 | C# 10 周专题 + 自测题 | 每周专题 |

## 4. 唯一进度源

`docs/exec-plans/active/W<n>.md`。其他文档只描述「是什么/为什么」，不记「做到哪」。
这是总纲 §6 的原话：「本计划只允许存在一个进度文件」。
