# -*- coding: utf-8 -*-
import sys
import io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')

import paramiko

HOST = "111.229.139.80"
USER = "root"
PASS = "Ouxuanze@qq#$@"

def run(ssh, cmd):
    print(f"\n>>> {cmd}")
    _, out, err = ssh.exec_command(cmd, timeout=15)
    o = out.read().decode('utf-8', errors='replace').strip()
    e = err.read().decode('utf-8', errors='replace').strip()
    if o: print(o)
    if e: print("[err]", e)

ssh = paramiko.SSHClient()
ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
print("connecting...")
ssh.connect(HOST, port=22, username=USER, password=PASS, timeout=15)
print("[OK] connected")

run(ssh, "nginx -v 2>&1 || echo NOT_INSTALLED")
run(ssh, "systemctl is-active nginx 2>/dev/null || echo nginx_not_active")
run(ssh, "ls /etc/nginx/conf.d/ 2>/dev/null || echo NO_CONFD")
run(ssh, "cat /etc/nginx/conf.d/*.conf 2>/dev/null || echo NO_CONF_FILES")
run(ssh, "ls /etc/letsencrypt/live/ 2>/dev/null || echo NO_LETSENCRYPT")
run(ssh, "ss -tlnp | grep -E '443|9001|80'")
run(ssh, "pm2 list 2>/dev/null")
run(ssh, "curl -s -o /dev/null -w '%{http_code}' https://kpbl.jiuqian2025.com/health 2>/dev/null || echo HTTPS_FAIL")

ssh.close()
print("\n[DONE]")
