# ADR-0004 · 部署用「Actions 构建 + scp 产物 + 软链切换」，不用 Docker 镜像

- 状态：已采纳（已实测）
- 日期：2026-12-11
- 决策者：本人

## 背景

服务器：阿里云 ECS，**1.6G 内存 / 2 核**，已跑青龙面板等容器，剩余可用内存约 600–800MB。
需要决定：怎么把 .NET 8 应用部署上去。

## 备选方案

| 方案 | 优点 | 缺点 | 实测 |
|---|---|---|---|
| **A. Actions 构建 → scp tar.gz → 解包 releases/<sha> → 切 current 软链（选）** | 服务器零构建；回滚 = 切软链；产物小 | 需要服务器端脚本 | scp 5MB **1.06s**（≈4.8MB/s） |
| B. 构建 Docker 镜像 → push ghcr.io → 服务器 pull | 环境完全一致 | 服务器要 pull 镜像 | **4 分钟没下完一层**，超时 |
| C. 服务器上 `dotnet publish` | 无需传输 | 内存不够 | `publish` 峰值 **700MB+**，与青龙抢内存会 OOM |
| D. 自包含发布（self-contained） | 服务器不用装运行时 | 包体 90MB+ | 传输时间 ×18，且没必要（基础镜像自带运行时） |

## 决策

选 **A**。已实测跑通：

```
Actions:  dotnet publish -c Release -r linux-x64 --self-contained false -o ./_out
          → 删 *.pdb *.xml → tar.gz（约 5MB）
          ↓ scp
服务器:   /tmp/mes-api-<sha>.tar.gz
          → 解包到 ~/apps/mes-api/releases/<sha>/
          → ln -sfn releases/<sha> current
          → docker compose up -d（容器挂载 ./current:/app:ro）
          → 健康检查 /mes-api/api/v1/... 返回 200
          → 失败则 ln -sfn 回上一个 releases 目录
```

## 理由

1. **镜像方案在这台机器上不可行**（实测数据在上表），不是"不够优雅"而是"跑不通"。
2. **软链切换让回滚变成一条命令**，且回滚不依赖 CI 是否可用——服务器上手动 `ln -sfn` 即可。
3. **容器只用官方基础镜像 + 挂载**，所以既保留了容器隔离（依赖、网络、内存限制），又不需要传镜像。

## 后果

**正面**
- 部署一次约 40s（构建 25s + 传输 2s + 切换 10s）
- 保留最近 N 个 release，回滚秒级
- 服务器不装 .NET SDK，只跑运行时容器

**负面（已接受）**
- 需要维护 `scripts/deploy.sh`（约 60 行 bash）
- 产物目录会累积，需要定期清理旧 release（已在脚本里保留最近 5 个）
- 「容器里挂载只读目录」不是最优雅的容器用法，但在这台机器上是最优解

**必须遵守**
- `--self-contained false`，否则包体从 5MB 涨到 90MB
- 删除 `*.pdb`/`*.xml` 后再打包
- `docker-compose.yml` 里的 `mem_limit` 必须保留（`mes-api: 320m`、`mes-pg: 200m`），否则 OOM 会带走整机
- 健康检查用 `bash -c '</dev/tcp/...'`，因为 `aspnet:8.0` 镜像里**没有 curl 和 wget**

## 相关

- `docs/ops/RUNBOOK.md`
- `.github/workflows/deploy.yml`
