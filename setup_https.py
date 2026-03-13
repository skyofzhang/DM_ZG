# -*- coding: utf-8 -*-
"""
最终方案：
1. acme.sh 切换到 Let's Encrypt (避免 ZeroSSL 国内网络问题)
2. DNS-01 申请证书（已验证 DNSPod 记录添加成功）
3. 修改 Node.js index.js 在端口 443 启动 HTTPS 服务器
4. 重启服务
"""
import sys, io, time
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
import paramiko

SERVER_IP   = "111.229.139.80"
DOMAIN_FULL = "kpbl2.jiuqian2025.com"
DP_Id       = "617868"
DP_Key      = "ea0a71b44cac178a55f142bb85115e49"

ssh = paramiko.SSHClient()
ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
ssh.connect(SERVER_IP, port=22, username='root', password='Ouxuanze@qq#$@', timeout=20)
print("[OK] SSH 已连接\n")

def run(ssh, cmd, desc="", timeout=300):
    print(f">>> {desc or cmd[:80]}")
    _, out, err = ssh.exec_command(cmd, timeout=timeout)
    o = out.read().decode('utf-8', errors='replace').strip()
    e = err.read().decode('utf-8', errors='replace').strip()
    if o: print(o)
    if e and 'WARNING' not in e.upper(): print("[err]", e[:800])
    print()
    return o

# ====== Step 1: 切换 acme.sh CA 到 Let's Encrypt ======
print("=== Step 1: 切换 acme.sh 到 Let's Encrypt CA ===")
run(ssh, "/root/.acme.sh/acme.sh --set-default-ca --server letsencrypt 2>&1", "切换 CA")

# ====== Step 2: 申请证书 ======
print("=== Step 2: 申请 SSL 证书 (Let's Encrypt + DNSPod DNS-01) ===")

# 先清理旧的失败记录（如果有）
run(ssh, f"rm -rf /root/.acme.sh/{DOMAIN_FULL}_ecc 2>/dev/null; echo 'cleaned'", "清理旧记录")

print(">>> 申请证书（DNS-01，等待120秒DNS传播）...")
cert_out = run(ssh,
    f"DP_Id='{DP_Id}' DP_Key='{DP_Key}' "
    f"/root/.acme.sh/acme.sh --issue --dns dns_dp -d {DOMAIN_FULL} "
    f"--dnssleep 120 2>&1",
    "acme.sh issue (Let's Encrypt)", timeout=600)

success = ("Cert success" in cert_out or
           "Your cert is in" in cert_out or
           "Cert success." in cert_out)

if not success:
    print(f"[WARN] acme.sh 输出末尾:\n{cert_out[-500:]}")
    # 检查是否是 rate limit 或其他可恢复的错误
    if "too many" in cert_out.lower():
        print("[INFO] Let's Encrypt 频率限制，请等待后再试")
        ssh.close()
        exit(1)
    print("[INFO] 继续尝试安装证书（可能部分成功）...")
else:
    print("[OK] 证书申请成功！")

# ====== Step 3: 安装证书到指定路径 ======
print("=== Step 3: 安装证书 ===")
run(ssh, "mkdir -p /etc/ssl/kpbl2", "创建证书目录")
install_out = run(ssh,
    f"/root/.acme.sh/acme.sh --install-cert -d {DOMAIN_FULL} "
    f"--cert-file /etc/ssl/kpbl2/cert.pem "
    f"--key-file /etc/ssl/kpbl2/key.pem "
    f"--fullchain-file /etc/ssl/kpbl2/fullchain.pem 2>&1",
    "安装证书到 /etc/ssl/kpbl2/")

# 检查证书文件是否正确安装
cert_check = run(ssh,
    "ls -la /etc/ssl/kpbl2/ && openssl x509 -in /etc/ssl/kpbl2/fullchain.pem -noout -subject -dates 2>&1 | head -5",
    "验证证书文件")

if "fullchain.pem" not in cert_check and "notBefore" not in cert_check:
    print("[ERROR] fullchain.pem 未正确安装，退出")
    print(cert_check)
    ssh.close()
    exit(1)

# ====== Step 4: 修改 Node.js index.js 添加 HTTPS 服务器 ======
print("=== Step 4: 修改 index.js 添加 HTTPS 服务器 (端口 443) ===")

# 读取现有 index.js（实际路径：/root/DM_ZG/Server/src/index.js）
SERVER_INDEX_JS = '/root/DM_ZG/Server/src/index.js'
sftp = ssh.open_sftp()
with sftp.open(SERVER_INDEX_JS, 'r') as f:
    existing_code = f.read().decode('utf-8')

# 检查是否已有 HTTPS 代码
if 'httpsServer' in existing_code or 'HTTPS for Douyin' in existing_code:
    print("[OK] index.js 已有 HTTPS 支持，跳过修改")
else:
    # 在 gracefulShutdown 函数之前插入 HTTPS 代码
    https_block = """
// ==================== HTTPS for Douyin API (port 443) ====================
(function startHttpsServer() {
  try {
    const https = require('https');
    const fs = require('fs');
    const CERT = '/etc/ssl/kpbl2/fullchain.pem';
    const KEY  = '/etc/ssl/kpbl2/key.pem';
    if (!fs.existsSync(CERT) || !fs.existsSync(KEY)) {
      console.warn('[KPBL] SSL certs not found at /etc/ssl/kpbl2/, HTTPS server skipped');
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
    // 优雅关闭时也关闭 HTTPS 服务器
    process.once('SIGTERM_HTTPS', () => httpsServer.close());
  } catch(e) {
    console.warn('[KPBL] HTTPS server not started:', e.message);
  }
})();

"""
    # 在 gracefulShutdown 函数定义之前插入
    insert_marker = '// ==================== 优雅关闭 ===================='
    if insert_marker in existing_code:
        new_code = existing_code.replace(insert_marker, https_block + insert_marker)
        with sftp.open(SERVER_INDEX_JS, 'w') as f:
            f.write(new_code)
        print("[OK] index.js HTTPS 代码已插入")
    else:
        # 如果找不到标记，追加到文件末尾（在最后的 server.listen 之后）
        new_code = existing_code + "\n" + https_block
        with sftp.open(SERVER_INDEX_JS, 'w') as f:
            f.write(new_code)
        print("[OK] index.js HTTPS 代码已追加")

sftp.close()

# ====== Step 5: 重启 Node.js 服务 ======
print("=== Step 5: 重启 Node.js 服务 ===")

# 检查服务管理方式（pm2 or systemd or screen）
pm2_check = run(ssh, "which pm2 2>/dev/null | wc -l", "检查 pm2").strip()
systemd_check = run(ssh, "systemctl is-active kpbl 2>/dev/null || echo inactive", "检查 systemd kpbl").strip()

if pm2_check == "1":
    pm2_list = run(ssh, "pm2 list 2>&1 | head -20", "pm2 进程列表")
    run(ssh, "pm2 restart kpbl 2>&1 | tail -5", "重启 pm2 kpbl", timeout=30)
elif "active" in systemd_check:
    run(ssh, "systemctl restart kpbl", "重启 kpbl 服务")
else:
    # 查找正在运行的 node 进程
    node_pid = run(ssh, "pgrep -f 'node.*index.js' 2>/dev/null | head -1", "查找 node 进程").strip()
    if node_pid:
        run(ssh, f"kill {node_pid}", f"停止旧进程 pid={node_pid}")
        time.sleep(2)
    # 查找 server 目录并重启
    server_dir = run(ssh, "ls /root/kpbl/Server/src/index.js 2>/dev/null || ls /root/*/Server/src/index.js 2>/dev/null | head -1", "查找服务目录").strip()
    if server_dir:
        server_path = server_dir
    else:
        server_path = "/root/kpbl/Server/src/index.js"
    run(ssh, f"nohup node {server_path} > /tmp/kpbl.log 2>&1 &", f"启动 node server")
    time.sleep(3)

# 等待服务启动
time.sleep(5)
run(ssh, "pgrep -a node 2>&1 | head -5", "检查 node 进程")
run(ssh, "ss -tlnp | grep -E '9001|443' 2>&1", "检查端口监听")

# ====== Step 6: 验证 ======
print("=== Step 6: 验证 HTTPS ===")
time.sleep(3)

# 本地验证
http_result = run(ssh, "curl -s -o /dev/null -w '%{http_code}' http://localhost:9001/health", "本地 HTTP /health")
https_result = run(ssh,
    f"curl -s -o /dev/null -w '%{{http_code}}' https://localhost/health --resolve {DOMAIN_FULL}:443:127.0.0.1 "
    f"--cacert /etc/ssl/kpbl2/fullchain.pem 2>&1",
    "本地 HTTPS /health (自签验证)")

# 外部验证
ext_result = run(ssh,
    f"curl -s -o /dev/null -w '%{{http_code}}' https://{DOMAIN_FULL}/health 2>&1",
    "外部 HTTPS 验证")

print(f"\n本地 HTTP (9001): {http_result}")
print(f"本地 HTTPS (443): {https_result}")
print(f"外部 HTTPS 验证: {ext_result}")

if "200" in ext_result:
    print(f"\n✅ 成功！https://{DOMAIN_FULL}/api/douyin/push 已就绪")
else:
    # 显示日志帮助诊断
    run(ssh, "tail -20 /tmp/kpbl.log 2>/dev/null || journalctl -u kpbl -n 20 --no-pager 2>/dev/null || pm2 logs --lines 20 2>/dev/null", "服务日志")
    run(ssh, f"curl -v https://{DOMAIN_FULL}/health 2>&1 | head -30", "详细 HTTPS 诊断", timeout=30)

# ====== Step 7: 配置证书自动续期 ======
print("=== Step 7: 证书自动续期配置 ===")
reload_cmd = ""
if pm2_check == "1":
    reload_cmd = "pm2 restart kpbl"
elif "active" in systemd_check:
    reload_cmd = "systemctl restart kpbl"
else:
    reload_cmd = "pgrep -f 'node.*index.js' | xargs kill; nohup node /root/kpbl/Server/src/index.js > /tmp/kpbl.log 2>&1 &"

run(ssh,
    f"/root/.acme.sh/acme.sh --install-cert -d {DOMAIN_FULL} "
    f"--cert-file /etc/ssl/kpbl2/cert.pem "
    f"--key-file /etc/ssl/kpbl2/key.pem "
    f"--fullchain-file /etc/ssl/kpbl2/fullchain.pem "
    f"--reloadcmd '{reload_cmd}' 2>&1",
    "配置证书自动续期+重启服务")

ssh.close()
print("\n[DONE]")
print(f"\n📋 配置 Douyin 开发者后台:")
print(f"   推送URL: https://{DOMAIN_FULL}/api/douyin/push")
