# setup-server-domain

为本项目（卡皮巴拉整蛊冲冲冲）在腾讯云服务器上配置域名 HTTPS 的完整流程。

## 适用场景

- 需要更换域名或子域名
- SSL 证书过期需要重新申请
- 服务器迁移后重新配置

## 已知环境信息

- **服务器**：`111.229.139.80`（腾讯云，OpenCloudOS 9.4）
- **SSH**：`root / Ouxuanze@qq#$@`
- **DNS 服务商**：DNSPod API Token `617868,ea0a71b44cac178a55f142bb85115e49`（ID: 617868，Key: ea0a71b44cac178a55f142bb85115e49）
- **一级域名**：`jiuqian2025.com`
- **当前子域名**：`kpbl2.jiuqian2025.com`（旧项目用 kpbl，新项目用 kpbl2）
- **进程管理**：pm2，应用名 `kpbl`
- **服务器端代码路径**：`/root/DM_ZG/Server/src/index.js`

## 执行步骤

请按以下顺序执行，每步都用 Python paramiko SSH 脚本完成：

### Step 1：DNS A 记录

运行 `E:\AIProject\DM_ZG\setup_domain.py` 的 DNS 部分，或手动调用 DNSPod API：
- 接口：`POST https://dnsapi.cn/Record.Create`
- 参数：`domain=jiuqian2025.com, sub_domain=<新子域名>, record_type=A, value=111.229.139.80, ttl=600`

验证：`nslookup <新域名> 8.8.8.8` 应返回 `111.229.139.80`

### Step 2：SSL 证书（acme.sh + Let's Encrypt + DNSPod DNS-01）

**注意事项**：
- 不能用 nginx（OpenCloudOS 9.4 dnf 排除了 nginx，且依赖 `libcrypt.so.2` 不可用）
- 不能用 ZeroSSL（国内服务器验证失败，libcurl error 56）
- certbot TTL 设为 60 会被 DNSPod 拒绝（免费账户最低 TTL=600）
- 必须用 **Let's Encrypt** CA + **acme.sh** + **DNS-01 挑战**（`--dnssleep 120` 等待 2 分钟 DNS 传播）

```bash
# 安装 acme.sh（如未安装）
curl -sSL https://get.acme.sh | sh -s email=admin@jiuqian2025.com

# 切换到 Let's Encrypt CA（重要！默认是 ZeroSSL，国内会失败）
/root/.acme.sh/acme.sh --set-default-ca --server letsencrypt

# 申请证书（DP_Id 和 DP_Key 是 DNSPod Token 的两部分）
DP_Id='617868' DP_Key='ea0a71b44cac178a55f142bb85115e49' \
  /root/.acme.sh/acme.sh --issue --dns dns_dp -d <新域名> --dnssleep 120

# 安装证书
mkdir -p /etc/ssl/<新域名简称>
/root/.acme.sh/acme.sh --install-cert -d <新域名> \
  --cert-file /etc/ssl/<新域名简称>/cert.pem \
  --key-file /etc/ssl/<新域名简称>/key.pem \
  --fullchain-file /etc/ssl/<新域名简称>/fullchain.pem \
  --reloadcmd 'pm2 restart kpbl'
```

### Step 3：Node.js 添加 HTTPS 服务器（端口 443）

在 `/root/DM_ZG/Server/src/index.js` 的 `// ==================== 优雅关闭 ====================` 标记**之前**插入：

```javascript
// ==================== HTTPS for Douyin API (port 443) ====================
(function startHttpsServer() {
  try {
    const https = require('https');
    const fs = require('fs');
    const CERT = '/etc/ssl/<新域名简称>/fullchain.pem';
    const KEY  = '/etc/ssl/<新域名简称>/key.pem';
    if (!fs.existsSync(CERT) || !fs.existsSync(KEY)) {
      console.warn('[KPBL] SSL certs not found, HTTPS server skipped');
      return;
    }
    const httpsServer = https.createServer({
      cert: fs.readFileSync(CERT),
      key: fs.readFileSync(KEY)
    }, app);
    httpsServer.listen(443, () => {
      console.log('[KPBL] HTTPS server on port 443 (Douyin push API)');
    });
    httpsServer.on('error', (err) => {
      console.error('[KPBL] HTTPS server error:', err.message);
    });
  } catch(e) {
    console.warn('[KPBL] HTTPS server not started:', e.message);
  }
})();
```

### Step 4：推送密钥

生成新密钥（32位字母数字）并写入 `/root/DM_ZG/Server/.env`：
```
DOUYIN_PUSH_SECRET=<生成的密钥>
```

生成命令（本地 Python）：
```python
import secrets, string
print(''.join(secrets.choice(string.ascii_letters + string.digits) for _ in range(32)))
```

### Step 5：重启并验证

```bash
pm2 restart kpbl
# 等待 5 秒
curl -s https://<新域名>/health  # 应返回 {"status":"ok","rooms":0}
ss -tlnp | grep -E '443|9001'   # 443 和 9001 都应在监听
```

### Step 6：更新 Unity 客户端代码

修改以下文件中的 `httpUrl`（`serverUrl` ws:// 直连 IP 不需要改）：
- `Assets/Scripts/Config/GameConfig.cs` → `httpUrl = "https://<新域名>"`
- `Assets/Scripts/Core/NetworkManager.cs` → `httpUrl = "https://<新域名>"`
- `Assets/Editor/SceneUpdater.cs` → `net.httpUrl = "https://<新域名>"`
- 运行 `Assets/Editor/UpdateHttpUrl.cs` 脚本更新场景中的 NetworkManager 组件

### Step 7：抖音开发者后台配置

在抖音开放平台「小玩法」→「数据推送配置」填写：
- 推送 URL（礼物/评论/点赞填同一个）：`https://<新域名>/api/douyin/push`
- 推送密钥：Step 4 生成的密钥

## 重要脚本文件

以下脚本已测试可用，可参考或直接运行（需更新域名相关变量）：

| 脚本 | 说明 |
|------|------|
| `E:\AIProject\DM_ZG\setup_domain.py` | DNS A 记录 + 早期 nginx 方案（nginx 部分已废弃） |
| `E:\AIProject\DM_ZG\setup_https.py` | 完整的 acme.sh + Node.js HTTPS 配置（推荐复用） |
| `E:\AIProject\DM_ZG\deploy_push_secret.py` | 推送密钥写入 .env 并重启 |
| `E:\AIProject\DM_ZG\check_server2.py` | 服务器状态诊断（端口/进程/证书/pm2） |

## 当前生产配置（已部署）

- 域名：`kpbl2.jiuqian2025.com`
- 推送 URL：`https://kpbl2.jiuqian2025.com/api/douyin/push`
- 推送密钥：`qK858kRxeJ8KyLqaLnOoxsYvEJvHahiX`
- 证书有效期：2026-03-04 ~ 2026-06-02（acme.sh 自动续期）
