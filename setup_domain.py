# -*- coding: utf-8 -*-
import sys, io, urllib.request, urllib.parse, json, time
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')

import paramiko

DNSPOD_TOKEN = "617868,ea0a71b44cac178a55f142bb85115e49"
DOMAIN = "jiuqian2025.com"
SUBDOMAIN = "kpbl2"
SERVER_IP = "111.229.139.80"

# ==================== Step 1: DNSPod API 添加 A 记录 ====================
def dnspod_api(action, params):
    base_params = {
        "login_token": DNSPOD_TOKEN,
        "format": "json",
        "lang": "cn",
        "error_on_empty": "no",
    }
    base_params.update(params)
    data = urllib.parse.urlencode(base_params).encode('utf-8')
    req = urllib.request.Request(
        f"https://dnsapi.cn/{action}",
        data=data,
        headers={"Content-Type": "application/x-www-form-urlencoded",
                 "User-Agent": "DM_ZG/1.0 (admin@jiuqian2025.com)"}
    )
    with urllib.request.urlopen(req, timeout=15) as r:
        return json.loads(r.read().decode('utf-8'))

print("=== Step 1: 添加 DNS A 记录 ===")

# 查询是否已存在 kpbl2 记录
res = dnspod_api("Record.List", {"domain": DOMAIN, "sub_domain": SUBDOMAIN})
print(f"查询现有记录: {res['status']['message']}")

existing = []
if res['status']['code'] == '1' and 'records' in res:
    existing = [r for r in res['records'] if r['name'] == SUBDOMAIN and r['type'] == 'A']

if existing:
    rec = existing[0]
    if rec['value'] == SERVER_IP:
        print(f"[OK] 记录已存在且正确: {SUBDOMAIN}.{DOMAIN} → {SERVER_IP} (id={rec['id']})")
    else:
        # 更新记录
        res2 = dnspod_api("Record.Modify", {
            "domain": DOMAIN,
            "record_id": rec['id'],
            "sub_domain": SUBDOMAIN,
            "record_type": "A",
            "record_line": "默认",
            "value": SERVER_IP,
        })
        print(f"[OK] 更新记录: {SUBDOMAIN}.{DOMAIN} → {SERVER_IP}: {res2['status']['message']}")
else:
    # 创建记录
    res2 = dnspod_api("Record.Create", {
        "domain": DOMAIN,
        "sub_domain": SUBDOMAIN,
        "record_type": "A",
        "record_line": "默认",
        "value": SERVER_IP,
        "ttl": "600",
    })
    print(f"[OK] 创建记录: {SUBDOMAIN}.{DOMAIN} → {SERVER_IP}: {res2['status']['message']}")
    print(f"     record_id={res2.get('record', {}).get('id', 'N/A')}")

# ==================== Step 2: SSH 安装 nginx + certbot + SSL ====================
print("\n=== Step 2: 服务器安装 nginx + SSL ===")
print("等待 DNS 传播 5 秒...")
time.sleep(5)

ssh = paramiko.SSHClient()
ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
ssh.connect(SERVER_IP, port=22, username='root', password='Ouxuanze@qq#$@', timeout=20)
print("[OK] SSH 已连接")

def run(ssh, cmd, desc="", timeout=120):
    print(f"\n>>> {desc or cmd}")
    _, out, err = ssh.exec_command(cmd, timeout=timeout)
    o = out.read().decode('utf-8', errors='replace').strip()
    e = err.read().decode('utf-8', errors='replace').strip()
    if o: print(o)
    if e and 'WARNING' not in e and 'warning' not in e: print("[err]", e[:500])
    return o

# 安装 nginx
run(ssh, "dnf install -y nginx 2>&1 | tail -5", "安装 nginx", timeout=180)
run(ssh, "systemctl enable nginx && systemctl start nginx", "启动 nginx")
run(ssh, "systemctl is-active nginx", "nginx 状态")

# 安装 certbot（EPEL + snap 或 dnf）
run(ssh, "dnf install -y epel-release 2>&1 | tail -3", "安装 EPEL", timeout=120)
run(ssh, "dnf install -y certbot python3-certbot-nginx 2>&1 | tail -5", "安装 certbot", timeout=180)

# 先创建 nginx 基础配置（用于 certbot HTTP-01 验证）
nginx_conf = f"""server {{
    listen 80;
    server_name kpbl2.jiuqian2025.com;
    location / {{
        proxy_pass http://127.0.0.1:9001;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection "upgrade";
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
        proxy_read_timeout 3600;
        proxy_send_timeout 3600;
    }}
}}
"""

# 写入 nginx 配置文件
sftp = ssh.open_sftp()
with sftp.open('/etc/nginx/conf.d/kpbl2.conf', 'w') as f:
    f.write(nginx_conf)
sftp.close()
print("\n[OK] nginx 配置已写入 /etc/nginx/conf.d/kpbl2.conf")

run(ssh, "nginx -t 2>&1", "验证 nginx 配置")
run(ssh, "systemctl reload nginx", "reload nginx")

# 申请 SSL 证书
print("\n>>> 申请 Let's Encrypt SSL 证书（最多60秒）...")
cert_result = run(ssh,
    "certbot --nginx -d kpbl2.jiuqian2025.com --non-interactive --agree-tos -m admin@jiuqian2025.com 2>&1",
    "certbot 申请证书", timeout=120)

if "Congratulations" in cert_result or "Successfully" in cert_result or "Certificate not yet due" in cert_result:
    print("[OK] SSL 证书申请成功！")
elif "error" in cert_result.lower() or "Error" in cert_result:
    print("[WARN] certbot 可能遇到问题，查看输出...")

run(ssh, "systemctl reload nginx", "reload nginx (SSL)")
run(ssh, "systemctl status nginx --no-pager | head -5", "nginx 最终状态")

# 验证
print("\n=== Step 3: 验证 HTTPS 是否正常 ===")
run(ssh, "curl -s -o /dev/null -w 'HTTP状态码: %{http_code}' https://kpbl2.jiuqian2025.com/health 2>/dev/null || echo '需等待DNS传播'", "验证 HTTPS")

ssh.close()
print("\n[DONE] 全部完成！")
print("推送URL: https://kpbl2.jiuqian2025.com/api/douyin/push")
