# RUNBOOK · 部署与运维手册

> 读者：**未来的你，凌晨两点，线上挂了**。
> 所以本文只写**可复制的命令**，不写原理。原理在 ADR 里。
> 所有命令都在 2026-12-11 的实测环境中验证过；标注「实测」的地方有真实数字。

## 0. 环境速查（贴墙上）

| 项 | 值 |
|---|---|
| 服务器 | 阿里云 ECS，2 核 / **1.6G 内存**（可用约 600–800M） |
| 公网 IP | `120.26.184.6` |
| SSH | `ssh aliyun`（用户 `zkiki`，**端口 12777**，非 22） |
| 系统 | Ubuntu + Docker |
| 域名 | `luziii.online`（HTTPS，已有证书） |
| 前端 | `https://luziii.online/mes/` → Nginx 静态 |
| 后端 | `https://luziii.online/mes-api/...` → 反代 `mes-api:5005` |
| 应用目录 | `~/apps/mes-api/` |
| 数据库 | 容器 `mes-pg`，postgres:16-alpine，`127.0.0.1:5433` |
| 部署方式 | Actions 构建 → scp tar.gz → 解包 `releases/<sha>` → 切 `current` 软链 |

**一条命令看全貌**：

```bash
ssh aliyun 'docker ps --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}"; free -m | head -2; ls -l ~/apps/mes-api/current'
```

---

## 1. 服务器初始化（从一台全新 Ubuntu 开始）

> 现有服务器已经跑起来了，**这一节是"重装/换机时照做"**，不需要再执行。
> 顺序不能乱：swap → docker → 内核参数 → 目录 → 端口 → 密钥。

### 1.1 时区与 swap（必须最先做）

服务器只有 1.6G 内存，**没有 swap 的话，`docker compose up` 碰上内存尖峰直接 OOM Killer 杀掉进程**。

```bash
sudo timedatectl set-timezone Asia/Shanghai
timedatectl                       # 期望：Time zone: Asia/Shanghai (CST, +0800)

free -m | grep -i swap            # 若 Swap 行全 0，继续
sudo fallocate -l 2G /swapfile
sudo chmod 600 /swapfile
sudo mkswap /swapfile
sudo swapon /swapfile
echo '/swapfile none swap sw 0 0' | sudo tee -a /etc/fstab

# 降低 swap 倾向：只在真没内存时才用，否则拖慢响应
echo 'vm.swappiness=10' | sudo tee -a /etc/sysctl.d/99-mes.conf
sudo sysctl -p /etc/sysctl.d/99-mes.conf

free -m | grep -i swap            # 期望：Swap 总量 2047
```

### 1.2 Docker

```bash
curl -fsSL https://get.docker.com | sudo sh
sudo usermod -aG docker $USER
newgrp docker                     # 或退出重登，让 docker 组生效
docker --version && docker compose version
```

**日志轮转必须配**（不配的话容器日志会把 40G 系统盘写满，这是最常见的"服务器莫名其妙挂了"原因）：

```bash
sudo tee /etc/docker/daemon.json >/dev/null <<'EOF'
{
  "log-driver": "json-file",
  "log-opts": { "max-size": "20m", "max-file": "3" },
  "live-restore": true
}
EOF
sudo systemctl restart docker
docker info | grep -A3 "Logging Driver"   # 期望：json-file
```

### 1.3 内核参数（PostgreSQL 需要）

```bash
sudo tee /etc/sysctl.d/99-mes.conf >/dev/null <<'EOF'
vm.swappiness = 10
kernel.shmmax = 268435456
kernel.shmall = 65536
net.core.somaxconn = 1024
net.ipv4.tcp_max_syn_backlog = 2048
net.ipv4.tcp_fin_timeout = 15
EOF
sudo sysctl -p /etc/sysctl.d/99-mes.conf
```

`shmmax/shmall` 是 PG 共享内存的上限。不配的话 PG 启动时可能报 `could not resize shared memory segment`。

### 1.4 目录约定

```bash
mkdir -p ~/apps/mes-api/{releases,db/pgdata,db/init}
cd ~/apps/mes-api
# 最终结构：
# ~/apps/mes-api/
# ├── current -> releases/<sha>        ← 软链，切换即发布
# ├── releases/
# │   ├── <sha1>/   (MesApi.dll 等)
# │   └── <sha2>/
# ├── db/
# │   ├── pgdata/                      ← PG 数据（绝不能放 releases 里！）
# │   └── init/                        ← 首次启动执行的 .sql
# ├── docker-compose.yml
# ├── .env                             ← chmod 600
# └── deploy.sh
```

> ⚠️ **`db/pgdata` 必须在 releases 之外**。放进去的话，切软链时数据库文件跟着换，等同于删库。

### 1.5 端口口径（只开三个）

| 端口 | 谁在用 | 暴露范围 |
|---|---|---|
| 12777 | SSH（**改过默认端口**） | 公网 |
| 80 / 443 | Nginx | 公网 |
| 5005 | mes-api | 仅 docker 网络内 |
| 5432 / 5433 | mes-pg | **仅 127.0.0.1** |

```bash
sudo ufw status verbose           # 或阿里云安全组，两处都要放行 80/443/12777
ss -tlnp | grep -E ':(80|443|5432|5433|5005)\s'
# 期望：5432/5433 显示 127.0.0.1:5433，不是 0.0.0.0:5433
```

> `0.0.0.0:5432` 是重大安全事故：公网扫描器 5 分钟内就会尝试爆破 PostgreSQL。

### 1.6 部署专用 SSH key（不是你的日常 key）

CI 用的 key 必须能单独吊销。**不要把自己的 `id_ed25519` 放进 GitHub Secrets**。

```bash
# 服务器上
ssh-keygen -t ed25519 -C "github-actions-mes-deploy" -f ~/.ssh/gha_deploy_ed25519 -N ""
cat ~/.ssh/gha_deploy_ed25519.pub >> ~/.ssh/authorized_keys
chmod 600 ~/.ssh/authorized_keys

# 本地：取回私钥，贴进 GitHub → Settings → Secrets → Actions
ssh aliyun 'cat ~/.ssh/gha_deploy_ed25519'
```

要到这 5 个 secret：

| Secret | 值 |
|---|---|
| `SSH_HOST` | `120.26.184.6` |
| `SSH_PORT` | `12777` |
| `SSH_USER` | `zkiki` |
| `SSH_KEY` | 上面 `gha_deploy_ed25519` 私钥**全文**（含 `-----BEGIN`/`END`） |
| `SSH_KNOWN_HOSTS` | `ssh-keyscan -p 12777 120.26.184.6 2>/dev/null` |

### 1.7 常用工具

```bash
sudo apt update && sudo apt install -y htop jq netcat-openbsd tree curl
```

---

## 2. 首次部署（从零到能访问）

### 2.1 写 `.env`（密码只在这里）

```bash
cd ~/apps/mes-api
umask 077
cat > .env <<'EOF'
POSTGRES_PASSWORD=<32位随机串>
EOF
chmod 600 .env

# 生成随机密码
openssl rand -base64 24 | tr -d '/+=' | head -c 32; echo
```

> ⚠️ 密码**不进 docker-compose.yml**。进了就等于进了 git 历史，`git log -p` 永远能翻出来。

### 2.2 `docker-compose.yml`

关键点（完整文件见 `deploy/docker-compose.yml`）：

```yaml
services:
  mes-pg:
    image: postgres:16-alpine
    container_name: mes-pg
    restart: unless-stopped
    environment:
      POSTGRES_DB: mes
      POSTGRES_USER: mes
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    ports: ["127.0.0.1:5433:5432"]        # 只绑本地
    volumes:
      - ./db/pgdata:/var/lib/postgresql/data
      - ./db/init:/docker-entrypoint-initdb.d:ro
    mem_limit: 200m
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U mes -d mes"]
      interval: 10s
      timeout: 5s
      retries: 5

  mes-api:
    image: mcr.microsoft.com/dotnet/aspnet:8.0
    container_name: mes-api
    restart: unless-stopped
    working_dir: /app
    entrypoint: ["dotnet", "MesApi.dll"]
    environment:
      ASPNETCORE_URLS: http://+:5005
      ASPNETCORE_ENVIRONMENT: Production
      ConnectionStrings__MesDb: "Host=mes-pg;Port=5432;Database=mes;Username=mes;Password=${POSTGRES_PASSWORD}"
    volumes:
      - ./current:/app:ro                  # 软链切换即发布
    mem_limit: 320m
    depends_on:
      mes-pg: { condition: service_healthy }
    healthcheck:
      # aspnet:8.0 镜像里没有 curl 也没有 wget，只能用 bash 的 /dev/tcp
      test: ["CMD-SHELL", "bash -c '</dev/tcp/127.0.0.1/5005' || exit 1"]
      interval: 15s
      timeout: 5s
      retries: 3
      start_period: 20s
    networks: [web]
```

**两个必须知道的坑**：
1. `healthcheck` 不能用 `curl -f http://localhost:5005/...`——`aspnet:8.0` 镜像**没装 curl/wget**，healthcheck 永远 unhealthy，继而 `depends_on` 把整个栈卡死。
2. `mem_limit` 不能省。没有限制的话，.NET 看到宿主机 1.6G 会把 GC 堆开到几百 M，和 `mes-pg` 一起把机器打死。

### 2.3 Nginx 子路径配置

**必须在现有 server 块里 include，不能新建 server 块**（新建同名 server_name 会 `conflicting server name`）。

`/etc/nginx/snippets/mes-locations.inc`（**后缀必须是 `.inc`**，`.conf` 会在 `http` 层被 include，而 `location` 不允许出现在 http 层）：

```nginx
# 后端反代
location /mes-api/ {
    set $mes_api "mes-api:5005";
    rewrite ^/mes-api/(.*)$ /$1 break;
    proxy_pass http://$mes_api;
    proxy_http_version 1.1;
    proxy_set_header Host $host;
    proxy_set_header X-Real-IP $remote_addr;
    proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_read_timeout 60s;
}

# 前端静态
location /mes/ {
    root /usr/share/nginx/html;
    try_files $uri $uri/ /mes/index.html;
    gzip_static on;
}

location ~* ^/mes/assets/ {
    root /usr/share/nginx/html;
    expires 30d;
    add_header Cache-Control "public, immutable";
}
```

在 `server { ... }` 里加一行：

```nginx
include /etc/nginx/snippets/mes-locations.inc;
```

**三个实测的坑**：

| 写法 | 现象 |
|---|---|
| `proxy_pass http://mes-api:5005/;`（带尾部斜杠 + 变量） | 后端收到 `GET /`，**所有接口 404** |
| `proxy_pass http://mes-api:5005;`（无变量） | Nginx 启动时 DNS 解析失败 → `host not found in upstream`，整个 nginx 起不来 |
| ✅ 用 `set $upstream` + `rewrite ... break` | 正常；且 mes-api 没起来时只该 location 502，不影响其他站点 |

**验证**：

```bash
sudo nginx -t && sudo systemctl reload nginx
curl -sS -o /dev/null -w "%{http_code}\n" https://luziii.online/mes/
curl -sS -o /dev/null -w "%{http_code}\n" https://luziii.online/mes-api/api/v1/lines
```

### 2.4 前端产物放置

```bash
sudo mkdir -p /usr/share/nginx/html/mes
# 把 apps/web/dist/* 传上去
rsync -avz --delete apps/web/dist/ aliyun:/tmp/mes-web/
ssh aliyun 'sudo rsync -a --delete /tmp/mes-web/ /usr/share/nginx/html/mes/'
```

---

## 3. 日常发布

### 3.1 自动（正常路径）

```bash
git push origin main        # → CI 绿 → 手动点 deploy（或 tag 触发）
```

`deploy.yml` 做四件事：
1. `dotnet publish -c Release -r linux-x64 --self-contained false -o ./_out`
2. 删 `*.pdb *.xml`，打 tar.gz（**约 5MB**）
3. scp 到服务器 `/tmp/mes-api-<sha>.tar.gz`
4. `ssh ... bash ~/apps/mes-api/deploy.sh <sha> /tmp/mes-api-<sha>.tar.gz`

### 3.2 手动（CI 挂了 / 紧急修）

```bash
# 本地构建
dotnet publish apps/api -c Release -r linux-x64 --self-contained false -o ./_out
rm -f ./_out/*.pdb ./_out/*.xml
tar czf /tmp/mes-api-manual.tar.gz -C ./_out .

# 上传并切换
scp -P 12777 /tmp/mes-api-manual.tar.gz aliyun:/tmp/
ssh aliyun 'bash ~/apps/mes-api/deploy.sh manual /tmp/mes-api-manual.tar.gz'
```

### 3.3 `deploy.sh` 做的事（解读）

```
1. 校验参数（sha + tar 路径）
2. mkdir -p releases/<sha> && tar xzf 到该目录
3. 记下切换前的 current 指向（用于回滚）
4. ln -sfn releases/<sha> current
5. docker compose up -d --no-deps mes-api
6. 循环 20 次 × 2s 探 /mes-api/api/v1/lines
7. 成功 → 清理旧 releases（保留最近 5 个）
   失败 → ln -sfn 回旧目录 + docker compose up -d mes-api + exit 1
```

**第 6 步是核心**：不健康检查就切，等于把故障发布出去；不做第 7 步回滚，等于每次发布都是赌博。

---

## 4. 回滚

### 4.1 软链回滚（秒级，首选）

```bash
ssh aliyun
cd ~/apps/mes-api
ls -1t releases/ | head -5          # 看有哪些版本
PREV=$(ls -1t releases/ | sed -n 2p)
ln -sfn "releases/$PREV" current
docker compose up -d --no-deps mes-api
sleep 8 && curl -s -o /dev/null -w "%{http_code}\n" https://luziii.online/mes-api/api/v1/lines
```

### 4.2 一键回滚脚本

```bash
ssh aliyun 'bash ~/apps/mes-api/deploy.sh --rollback'
```

### 4.3 数据库回滚（危险，先备份！）

代码回滚不改数据。**如果新版本跑了破坏性迁移**：

```bash
# 1. 先停 API，避免写入
ssh aliyun 'cd ~/apps/mes-api && docker compose stop mes-api'

# 2. 备份当前库（哪怕已经坏了，也要留证据）
ssh aliyun 'cd ~/apps/mes-api && docker compose exec -T mes-pg \
  pg_dump -U mes mes | gzip > /tmp/broken-$(date +%s).sql.gz'

# 3. 从最近的好备份恢复
ssh aliyun 'gunzip -c /tmp/backup-good.sql.gz | docker compose -f ~/apps/mes-api/docker-compose.yml exec -T mes-pg psql -U mes mes'

# 4. 切代码 + 起服务
```

> **本项目从 W1 起禁止破坏性迁移**（drop column / rename）。要改结构就「加新列 → 双写 → 迁移数据 → 删旧列」，分三个版本走。

---

## 5. 备份与恢复

### 5.1 每日备份（W8 落地，现在先手工）

```bash
ssh aliyun 'cd ~/apps/mes-api && \
  docker compose exec -T mes-pg pg_dump -U mes mes | gzip > ~/backup/mes-$(date +%F).sql.gz && \
  find ~/backup -name "mes-*.sql.gz" -mtime +14 -delete'
```

### 5.2 恢复演练（**W8 必须真做一次**）

```bash
# 1. 造一个假库
ssh aliyun 'docker run -d --name pg-restore-test -e POSTGRES_PASSWORD=t -e POSTGRES_DB=mes \
  -p 127.0.0.1:5434:5432 postgres:16-alpine'

# 2. 灌入备份
ssh aliyun 'gunzip -c ~/backup/mes-2026-01-01.sql.gz | \
  docker exec -i pg-restore-test psql -U postgres mes'

# 3. 校验行数
ssh aliyun 'docker exec pg-restore-test psql -U postgres mes -c \
  "SELECT (SELECT count(*) FROM mes_work_order) AS wo, (SELECT count(*) FROM mes_work_report) AS wr;"'

# 4. 收拾
ssh aliyun 'docker rm -f pg-restore-test'
```

**验收标准**：恢复后主路径（建工单→报工→查良率）能走通，且行数与线上一致（±当天的增量）。

---

## 6. 故障排查（按现象查）

### 6.1 网站 502

```bash
ssh aliyun 'docker ps -a --filter name=mes-api'    # 看是否 Exited
ssh aliyun 'docker logs --tail 100 mes-api'
```

| 日志现象 | 原因 | 处理 |
|---|---|---|
| `Unhandled exception. System.InvalidOperationException: JWT__KEY 未配置` | 环境变量没注入 | 检查 compose 的 `environment` |
| `Npgsql.NpgsqlException: Connection refused` | mes-pg 没起 / 端口错 | `docker ps`; 确认用 `Host=mes-pg;Port=5432`（容器内端口，不是 5433） |
| `OOMKilled`（`docker inspect` 看 `ExitCode 137`） | 内存超限 | 降 `mem_limit` 无用，要看是否内存泄漏；临时加 swap |
| 无日志、容器起不来 | 挂载目录空（`current` 指向不存在） | `ls -l current`，重新 `ln -sfn` |

### 6.2 网站 404（能连上但接口全 404）

**99% 是 Nginx 的 `proxy_pass` 写法问题**。见 §2.3 的坑表。
另一个可能：前端 `try_files` 少了 `/mes/index.html` 兜底，刷新子路由就 404。

### 6.3 登录后立刻 401

```bash
# 解码 token 看 exp
curl -s -X POST https://luziii.online/mes-api/api/v1/auth/login \
  -H 'Content-Type: application/json' -d '{"account":"admin","password":"..."}' | jq -r .data.accessToken \
  | cut -d. -f2 | base64 -d 2>/dev/null | jq .
```

| 现象 | 原因 |
|---|---|
| `exp` 正常但还是 401 | 服务器时间不对 → `date`；JWT 校验对时钟敏感 |
| `aud`/`iss` 不匹配 | 配置的 `Audience` 与签发时不一致 |
| 只在 HTTPS 下 401、HTTP 正常 | 反代没传 `X-Forwarded-Proto`，`UseHttpsRedirection` 把请求重定向掉了 |

### 6.4 数据库连不上

```bash
ssh aliyun 'docker exec mes-pg pg_isready -U mes'
ssh aliyun 'docker exec -it mes-pg psql -U mes -d mes -c "select 1"'
ssh aliyun 'docker logs --tail 50 mes-pg'
```

常见：`db/pgdata` 权限错（属主不是 999:999）→ `sudo chown -R 999:999 ~/apps/mes-api/db/pgdata`。

### 6.5 磁盘满

```bash
ssh aliyun 'df -h /; du -sh ~/apps/mes-api/releases/* | sort -h | tail -5; docker system df'
```

清理顺序：旧 releases（保留 3 个）→ `docker image prune -a`（注意别删在用的）→ 旧备份。

> **不要** `docker system prune -a --volumes`，会连 `mes-pg` 的命名卷一起删。

### 6.6 内存告急

```bash
ssh aliyun 'free -m; docker stats --no-stream --format "table {{.Name}}\t{{.MemUsage}}\t{{.MemPerc}}"'
```

期望：`mes-api` < 320M、`mes-pg` < 200M，合计 < 550M。
超了先看是不是慢查询把 PG 撑爆（§6.7）。治本手段是给 PG 配 `shared_buffers=128MB`（默认可能更大）。

### 6.7 慢查询

```bash
ssh aliyun 'docker exec mes-pg psql -U mes mes -c \
  "SELECT pid, now()-query_start AS dur, left(query,80) FROM pg_stat_activity \
   WHERE state='"'"'active'"'"' AND now()-query_start > interval '"'"'1s'"'"' ORDER BY dur DESC;"'
```

W8 会开启 `log_min_duration_statement = 200`，之后直接看 `docker logs mes-pg | grep duration`。

---

## 7. 本地开发环境

```bash
# 只起数据库（不动线上）
docker compose -f docker-compose.dev.yml up -d
# 或复用同名容器
docker start mes-pg-local

dotnet run --project apps/api       # http://localhost:5000，Swagger: /swagger
pnpm -C apps/web dev               # http://localhost:5173
```

**前端本地要连本地后端**：`apps/web/.env.development`：

```
VITE_API_BASE=http://localhost:5000/api/v1
```

**线上构建时**改成相对路径（这样 Nginx 子路径部署才不会跨域）：

```
VITE_API_BASE=/mes-api/api/v1
```

---

## 8. 检查清单（每次发布前 30 秒过一遍）

- [ ] CI 绿（不是"应该会绿"）
- [ ] `git log -1` 的 commit 是你要发的那个
- [ ] 本地 `dotnet test` 绿
- [ ] 如果改了迁移：先在**本地**跑 `dotnet ef database update` 成功
- [ ] 发完立刻验证三个 URL：
  - `https://luziii.online/mes/` → 200
  - `https://luziii.online/mes-api/api/v1/lines` → 200
  - 浏览器打开 `/mes/` 能登录（**curl 200 不代表页面能用**）
- [ ] 记一下当前 release sha（`ls -l current`），回滚要用
