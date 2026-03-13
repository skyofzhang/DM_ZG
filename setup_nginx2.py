# -*- coding: utf-8 -*-
import sys, io, time, urllib.request, urllib.parse, json
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
import paramiko

SERVER_IP = "111.229.139.80"
DOMAIN_FULL = "kpbl2.jiuqian2025.com"
DNSPOD_TOKEN = "617868,ea0a71b44cac178a55f142bb85115e49"
DNSPOD_DOMAIN = "jiuqian2025.com"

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
    if e and 'WARNING' not in e.upper(): print("[err]", e[:600])
    print()
    return o

def dnspod_api(action, params):
    base = {"login_token": DNSPOD_TOKEN, "format": "json", "lang": "cn", "error_on_empty": "no"}
    base.update(params)
    data = urllib.parse.urlencode(base).encode('utf-8')
    req = urllib.request.Request(f"https://dnsapi.cn/{action}", data=data,
        headers={"Content-Type": "application/x-www-form-urlencoded",
                 "User-Agent": "DM_ZG/1.0 (admin@jiuqian2025.com)"})
    with urllib.request.urlopen(req, timeout=15) as r:
        return json.loads(r.read().decode('utf-8'))

# ====== Step 1: 安装 libxcrypt-compat 解决 libcrypt.so.2 依赖 ======
print("=== Step 1: 安装 libxcrypt-compat ===")
run(ssh, "dnf install -y libxcrypt-compat 2>&1 | tail -5", "安装 libxcrypt-compat")
run(ssh, "dnf install -y nginx --disableexcludes=all 2>&1 | tail -8", "安装 nginx（官方源）", timeout=300)
run(ssh, "nginx -v 2>&1", "nginx 版本")

nginx_ok = run(ssh, "which nginx 2>/dev/null | wc -l", "检查 nginx").strip() == "1"
print(f"nginx 安装状态: {'OK' if nginx_ok else 'FAIL'}")

if nginx_ok:
    run(ssh, "mkdir -p /etc/nginx/conf.d && systemctl enable nginx && systemctl start nginx", "启动 nginx")

    # 写入 HTTP 配置
    nginx_conf = f"""server {{
    listen 80;
    server_name {DOMAIN_FULL};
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
    }}
}}
"""
    sftp = ssh.open_sftp()
    with sftp.open('/etc/nginx/conf.d/kpbl2.conf', 'w') as f:
        f.write(nginx_conf)
    sftp.close()
    run(ssh, "nginx -t 2>&1 && systemctl reload nginx", "载入 nginx 配置")

# ====== Step 2: certbot DNS 验证申请证书 ======
print("=== Step 2: certbot DNS 验证申请 SSL ===")

# 写 auth hook 脚本（certbot 调用，添加 TXT 记录）
auth_hook = f"""#!/bin/bash
# certbot DNS hook: add TXT record
python3 - <<'PYEOF'
import urllib.request, urllib.parse, json, time, sys

TOKEN = "{DNSPOD_TOKEN}"
DOMAIN = "{DNSPOD_DOMAIN}"
TXT_HOST = "_acme-challenge.kpbl2"
TXT_VAL  = "$CERTBOT_VALIDATION"

def api(action, params):
    base = {{"login_token": TOKEN, "format": "json", "lang": "cn", "error_on_empty": "no"}}
    base.update(params)
    data = urllib.parse.urlencode(base).encode()
    req = urllib.request.Request(f"https://dnsapi.cn/{{action}}", data=data,
        headers={{"Content-Type":"application/x-www-form-urlencoded","User-Agent":"certbot-hook/1.0"}})
    with urllib.request.urlopen(req, timeout=15) as r:
        return json.loads(r.read())

# 删除旧的 _acme-challenge 记录（如有）
res = api("Record.List", {{"domain": DOMAIN, "sub_domain": "_acme-challenge.kpbl2"}})
if res["status"]["code"] == "1" and "records" in res:
    for rec in res["records"]:
        api("Record.Remove", {{"domain": DOMAIN, "record_id": rec["id"]}})

# 添加新 TXT 记录
res = api("Record.Create", {{
    "domain": DOMAIN, "sub_domain": TXT_HOST,
    "record_type": "TXT", "record_line": "默认",
    "value": TXT_VAL, "ttl": "60"
}})
print(f"DNSPod TXT: {{res['status']['message']}}", file=sys.stderr)
time.sleep(30)  # 等待 DNS 传播
PYEOF
"""

cleanup_hook = f"""#!/bin/bash
python3 - <<'PYEOF'
import urllib.request, urllib.parse, json

TOKEN = "{DNSPOD_TOKEN}"
DOMAIN = "{DNSPOD_DOMAIN}"

def api(action, params):
    base = {{"login_token": TOKEN, "format": "json", "lang": "cn", "error_on_empty": "no"}}
    base.update(params)
    data = urllib.parse.urlencode(base).encode()
    req = urllib.request.Request(f"https://dnsapi.cn/{{action}}", data=data,
        headers={{"Content-Type":"application/x-www-form-urlencoded","User-Agent":"certbot-hook/1.0"}})
    with urllib.request.urlopen(req, timeout=15) as r:
        return json.loads(r.read())

res = api("Record.List", {{"domain": DOMAIN, "sub_domain": "_acme-challenge.kpbl2"}})
if res["status"]["code"] == "1" and "records" in res:
    for rec in res["records"]:
        api("Record.Remove", {{"domain": DOMAIN, "record_id": rec["id"]}})
        print(f"Removed TXT record {{rec['id']}}")
PYEOF
"""

sftp = ssh.open_sftp()
with sftp.open('/tmp/certbot_auth.sh', 'w') as f:
    f.write(auth_hook)
with sftp.open('/tmp/certbot_cleanup.sh', 'w') as f:
    f.write(cleanup_hook)
sftp.close()

run(ssh, "chmod +x /tmp/certbot_auth.sh /tmp/certbot_cleanup.sh", "设置 hook 权限")

print(">>> 通过 DNS-01 验证申请证书（约40秒）...")
cert_out = run(ssh,
    "certbot certonly --manual --preferred-challenges dns "
    "--manual-auth-hook /tmp/certbot_auth.sh "
    "--manual-cleanup-hook /tmp/certbot_cleanup.sh "
    f"-d {DOMAIN_FULL} --non-interactive --agree-tos -m admin@jiuqian2025.com 2>&1",
    "certbot DNS 验证", timeout=180)

if "Congratulations" in cert_out or "Certificate not yet due" in cert_out:
    print("[OK] 证书申请成功！")

    # 更新 nginx 为 HTTPS
    nginx_ssl = f"""server {{
    listen 80;
    server_name {DOMAIN_FULL};
    return 301 https://$host$request_uri;
}}
server {{
    listen 443 ssl;
    server_name {DOMAIN_FULL};
    ssl_certificate     /etc/letsencrypt/live/{DOMAIN_FULL}/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/{DOMAIN_FULL}/privkey.pem;
    ssl_protocols       TLSv1.2 TLSv1.3;
    ssl_ciphers         HIGH:!aNULL:!MD5;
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
    }}
}}
"""
    sftp = ssh.open_sftp()
    with sftp.open('/etc/nginx/conf.d/kpbl2.conf', 'w') as f:
        f.write(nginx_ssl)
    sftp.close()

    run(ssh, "nginx -t 2>&1 && systemctl reload nginx", "载入 HTTPS 配置")
    run(ssh, "(crontab -l 2>/dev/null; echo '0 3 * * * certbot renew --quiet && systemctl reload nginx') | sort -u | crontab -", "设置自动续期")

    time.sleep(2)
    result = run(ssh, f"curl -s -o /dev/null -w '%{{http_code}}' https://{DOMAIN_FULL}/health", "验证 HTTPS")
    if "200" in result:
        print(f"\n✅ 成功！https://{DOMAIN_FULL} 已正常工作")
        print(f"推送URL: https://{DOMAIN_FULL}/api/douyin/push")
    else:
        print(f"返回码: {result}（可能还在生效中）")
else:
    print(f"[INFO] certbot 输出:\n{cert_out[:1000]}")

ssh.close()
print("\n[DONE]")
