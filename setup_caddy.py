# -*- coding: utf-8 -*-
"""
方案：acme.sh (DNS-01 via DNSPod) + Caddy (reverse proxy)
- acme.sh 内置 dns_dp 驱动，避免 certbot TTL 问题
- Caddy 单二进制，无 libcrypt.so.2 依赖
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

# ====== Step 1: 安装 acme.sh ======
print("=== Step 1: 安装 acme.sh ===")
acme_ok = run(ssh, "test -f /root/.acme.sh/acme.sh && echo OK || echo MISSING", "检查 acme.sh")
if "MISSING" in acme_ok:
    run(ssh,
        "curl -sSL https://get.acme.sh | sh -s email=admin@jiuqian2025.com 2>&1 | tail -10",
        "安装 acme.sh", timeout=120)
else:
    print("acme.sh 已存在，跳过安装")

# ====== Step 2: 用 DNSPod API 申请证书 ======
print("=== Step 2: 申请 SSL 证书 (DNS-01 via DNSPod) ===")

# 先检查证书是否已存在
cert_exists = run(ssh,
    f"test -f /root/.acme.sh/{DOMAIN_FULL}/fullchain.cer && echo OK || echo MISSING",
    "检查现有证书")

if "MISSING" in cert_exists:
    print(">>> 申请新证书（DNS-01 自动验证，约60~120秒）...")
    cert_out = run(ssh,
        f"DP_Id='{DP_Id}' DP_Key='{DP_Key}' "
        f"/root/.acme.sh/acme.sh --issue --dns dns_dp -d {DOMAIN_FULL} "
        f"--dnssleep 60 2>&1",
        "acme.sh 申请证书", timeout=300)
    if "Cert success" in cert_out or "Your cert is in" in cert_out or "already valid" in cert_out.lower():
        print("[OK] 证书申请成功！")
    else:
        print(f"[WARN] acme.sh 输出:\n{cert_out[-1000:]}")
else:
    print("[OK] 证书已存在，跳过申请")

# 安装证书到 /etc/ssl/kpbl2/
run(ssh, "mkdir -p /etc/ssl/kpbl2", "创建证书目录")
install_out = run(ssh,
    f"/root/.acme.sh/acme.sh --install-cert -d {DOMAIN_FULL} "
    f"--cert-file /etc/ssl/kpbl2/cert.pem "
    f"--key-file /etc/ssl/kpbl2/key.pem "
    f"--fullchain-file /etc/ssl/kpbl2/fullchain.pem 2>&1",
    "安装证书到 /etc/ssl/kpbl2/", timeout=60)

cert_ready = run(ssh, "ls -la /etc/ssl/kpbl2/ 2>&1", "证书文件列表")

# ====== Step 3: 下载并安装 Caddy ======
print("=== Step 3: 安装 Caddy Web Server ===")
caddy_ok = run(ssh, "which caddy 2>/dev/null | wc -l", "检查 caddy").strip() == "1"

if not caddy_ok:
    # 尝试官方下载（国内服务器访问 GitHub releases 通常可行）
    print(">>> 下载 caddy v2.9.1 ...")
    dl_out = run(ssh,
        "curl -L 'https://github.com/caddyserver/caddy/releases/download/v2.9.1/caddy_2.9.1_linux_amd64.tar.gz' "
        "-o /tmp/caddy.tar.gz --connect-timeout 30 -w 'HTTP:%{http_code} Size:%{size_download}' 2>&1 | tail -3",
        "下载 caddy", timeout=180)

    # 检查是否下载成功
    dl_ok = run(ssh, "test -f /tmp/caddy.tar.gz && stat -c%s /tmp/caddy.tar.gz || echo 0", "").strip()
    if dl_ok and int(dl_ok) > 100000:
        run(ssh, "tar xzf /tmp/caddy.tar.gz -C /usr/local/bin caddy && chmod +x /usr/local/bin/caddy", "解压 caddy")
    else:
        print("[WARN] GitHub 下载失败，尝试 caddyserver.com 官方下载...")
        run(ssh,
            "curl -L 'https://caddyserver.com/api/download?os=linux&arch=amd64&idempotency=1' "
            "-o /usr/local/bin/caddy --connect-timeout 30 2>&1 | tail -3",
            "下载 caddy (官网)", timeout=180)
        run(ssh, "chmod +x /usr/local/bin/caddy", "设置权限")

    caddy_ver = run(ssh, "caddy version 2>&1", "caddy 版本")
    print(f"caddy 版本: {caddy_ver}")
else:
    print("caddy 已安装，跳过下载")

# ====== Step 4: 配置 Caddyfile（使用手动证书）======
print("=== Step 4: 配置 Caddy ===")

caddyfile = f"""{DOMAIN_FULL} {{
    tls /etc/ssl/kpbl2/fullchain.pem /etc/ssl/kpbl2/key.pem
    reverse_proxy localhost:9001 {{
        header_up Host {{host}}
        header_up X-Real-IP {{remote_host}}
        header_up X-Forwarded-For {{remote_host}}
        header_up X-Forwarded-Proto {{scheme}}
    }}
}}
"""

run(ssh, "mkdir -p /etc/caddy", "创建配置目录")
sftp = ssh.open_sftp()
with sftp.open('/etc/caddy/Caddyfile', 'w') as f:
    f.write(caddyfile)
sftp.close()
print("[OK] Caddyfile 已写入")

# 验证配置
run(ssh, "caddy validate --config /etc/caddy/Caddyfile 2>&1", "验证 Caddyfile")

# ====== Step 5: 创建 systemd 服务 ======
print("=== Step 5: 创建 caddy systemd 服务 ===")

service = """[Unit]
Description=Caddy Web Server
Documentation=https://caddyserver.com/docs/
After=network.target network-online.target
Requires=network-online.target

[Service]
User=root
ExecStart=/usr/local/bin/caddy run --environ --config /etc/caddy/Caddyfile
ExecReload=/usr/local/bin/caddy reload --config /etc/caddy/Caddyfile --force
TimeoutStopSec=5s
LimitNOFILE=1048576
PrivateTmp=true
Restart=on-failure
StartLimitInterval=86400
StartLimitBurst=5

[Install]
WantedBy=multi-user.target
"""

sftp = ssh.open_sftp()
with sftp.open('/etc/systemd/system/caddy.service', 'w') as f:
    f.write(service)
sftp.close()

run(ssh, "systemctl daemon-reload && systemctl enable caddy", "注册 caddy 服务")
run(ssh, "systemctl stop caddy 2>/dev/null; systemctl start caddy", "启动 caddy")
time.sleep(5)
run(ssh, "systemctl is-active caddy", "caddy 状态")
run(ssh, "journalctl -u caddy -n 30 --no-pager 2>&1", "caddy 启动日志")

# ====== Step 6: 验证 ======
print("=== Step 6: 验证 HTTPS ===")
time.sleep(5)
result = run(ssh,
    f"curl -k -s -o /dev/null -w '%{{http_code}}' https://{DOMAIN_FULL}/health 2>&1",
    "验证 HTTPS /health")

if "200" in result:
    print(f"\n✅ 成功！https://{DOMAIN_FULL} 已正常工作")
    print(f"Douyin 推送URL: https://{DOMAIN_FULL}/api/douyin/push")
else:
    print(f"返回码: {result}")
    # 额外诊断
    run(ssh, f"curl -v https://{DOMAIN_FULL}/health 2>&1 | head -30", "详细诊断", timeout=30)

# 设置证书自动续期
run(ssh,
    f"/root/.acme.sh/acme.sh --install-cert -d {DOMAIN_FULL} "
    f"--cert-file /etc/ssl/kpbl2/cert.pem "
    f"--key-file /etc/ssl/kpbl2/key.pem "
    f"--fullchain-file /etc/ssl/kpbl2/fullchain.pem "
    f"--reloadcmd 'systemctl reload caddy' 2>&1",
    "设置证书自动续期+重载 caddy")

ssh.close()
print("\n[DONE]")
