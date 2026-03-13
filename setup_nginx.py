# -*- coding: utf-8 -*-
import sys, io, time
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
import paramiko

SERVER_IP = "111.229.139.80"
DOMAIN = "kpbl2.jiuqian2025.com"

ssh = paramiko.SSHClient()
ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
ssh.connect(SERVER_IP, port=22, username='root', password='Ouxuanze@qq#$@', timeout=20)
print("[OK] SSH 已连接\n")

def run(ssh, cmd, desc="", timeout=180):
    print(f">>> {desc or cmd}")
    _, out, err = ssh.exec_command(cmd, timeout=timeout)
    o = out.read().decode('utf-8', errors='replace').strip()
    e = err.read().decode('utf-8', errors='replace').strip()
    if o: print(o)
    if e and 'WARNING' not in e.upper() and 'warning' not in e.lower():
        print("[err]", e[:800])
    print()
    return o

# 检查为什么 nginx 被过滤
run(ssh, "grep -r 'nginx' /etc/dnf/ /etc/yum.repos.d/ 2>/dev/null | grep -i exclude || echo 'no exclude rule found'", "检查 nginx 排除规则")

# 方案：从官方 nginx.org 源安装
nginx_repo = """[nginx-stable]
name=nginx stable repo
baseurl=http://nginx.org/packages/centos/9/$basearch/
gpgcheck=1
enabled=1
gpgkey=https://nginx.org/keys/nginx_signing.key
module_hotfixes=true
"""

sftp = ssh.open_sftp()
with sftp.open('/etc/yum.repos.d/nginx.repo', 'w') as f:
    f.write(nginx_repo)
sftp.close()
print(">>> 已添加 nginx 官方源\n")

run(ssh, "dnf install -y nginx --disableexcludes=all 2>&1 | tail -10", "从官方源安装 nginx", timeout=300)
run(ssh, "nginx -v 2>&1", "确认 nginx 版本")
run(ssh, "systemctl enable nginx && systemctl start nginx && systemctl is-active nginx", "启动 nginx")

# 防火墙放行 80 和 443
run(ssh, "firewall-cmd --permanent --add-service=http --add-service=https 2>/dev/null; firewall-cmd --reload 2>/dev/null; echo 'firewall ok'", "防火墙放行 80/443")

# 创建 nginx 目录（如不存在）
run(ssh, "mkdir -p /etc/nginx/conf.d", "创建 conf.d 目录")

# 写入 HTTP 配置（certbot 验证用）
nginx_conf = """server {
    listen 80;
    server_name kpbl2.jiuqian2025.com;

    location /.well-known/acme-challenge/ {
        root /var/www/certbot;
    }

    location / {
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
    }
}
"""
sftp = ssh.open_sftp()
with sftp.open('/etc/nginx/conf.d/kpbl2.conf', 'w') as f:
    f.write(nginx_conf)
sftp.close()
print(">>> nginx 配置已写入\n")

run(ssh, "mkdir -p /var/www/certbot", "创建 webroot 目录")
run(ssh, "nginx -t 2>&1", "验证 nginx 配置")
run(ssh, "systemctl reload nginx && systemctl is-active nginx", "reload nginx")

# 申请 SSL 证书（webroot 模式）
print(">>> 申请 Let's Encrypt SSL 证书...")
cert_out = run(ssh,
    "certbot certonly --webroot -w /var/www/certbot -d kpbl2.jiuqian2025.com "
    "--non-interactive --agree-tos -m admin@jiuqian2025.com 2>&1",
    "certbot 申请证书", timeout=120)

if "Congratulations" in cert_out or "Certificate not yet due" in cert_out or "Successfully" in cert_out:
    print("[OK] 证书申请成功！")

    # 更新 nginx 配置加入 HTTPS
    nginx_ssl_conf = """server {
    listen 80;
    server_name kpbl2.jiuqian2025.com;
    return 301 https://$host$request_uri;
}

server {
    listen 443 ssl;
    server_name kpbl2.jiuqian2025.com;

    ssl_certificate     /etc/letsencrypt/live/kpbl2.jiuqian2025.com/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/kpbl2.jiuqian2025.com/privkey.pem;
    ssl_protocols       TLSv1.2 TLSv1.3;
    ssl_ciphers         HIGH:!aNULL:!MD5;

    location / {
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
    }
}
"""
    sftp = ssh.open_sftp()
    with sftp.open('/etc/nginx/conf.d/kpbl2.conf', 'w') as f:
        f.write(nginx_ssl_conf)
    sftp.close()
    print(">>> HTTPS nginx 配置已写入\n")

    run(ssh, "nginx -t 2>&1 && systemctl reload nginx", "载入 HTTPS 配置")

    # 设置证书自动续期
    run(ssh, "(crontab -l 2>/dev/null; echo '0 3 * * * certbot renew --quiet && systemctl reload nginx') | sort -u | crontab -", "设置自动续期 cron")

    # 验证
    print(">>> 等待 3 秒后验证...")
    time.sleep(3)
    run(ssh, "curl -s -o /dev/null -w 'HTTPS状态码: %{http_code}' https://kpbl2.jiuqian2025.com/health", "验证 HTTPS 访问")

elif "DNS" in cert_out or "dns" in cert_out or "Timeout" in cert_out or "timeout" in cert_out:
    print("[WARN] DNS 可能还未完全传播，等 60 秒重试...")
    time.sleep(60)
    cert_out2 = run(ssh,
        "certbot certonly --webroot -w /var/www/certbot -d kpbl2.jiuqian2025.com "
        "--non-interactive --agree-tos -m admin@jiuqian2025.com 2>&1",
        "certbot 重试", timeout=120)
    print(cert_out2[:500])
else:
    print("[INFO] certbot 输出：", cert_out[:800])

ssh.close()
print("\n[DONE]")
