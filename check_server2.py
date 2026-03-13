# -*- coding: utf-8 -*-
import sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
import paramiko

ssh = paramiko.SSHClient()
ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
ssh.connect('111.229.139.80', port=22, username='root', password='Ouxuanze@qq#$@', timeout=15)
print("[OK] SSH\n")

def run(cmd):
    _, o, e = ssh.exec_command(cmd, timeout=30)
    out = o.read().decode('utf-8', 'replace').strip()
    err = e.read().decode('utf-8', 'replace').strip()
    print(f">>> {cmd}")
    if out: print(out)
    if err and 'Warning' not in err: print('[err]', err[:300])
    print()
    return out

run("pgrep -a node 2>&1")
run("find /root -name 'index.js' 2>/dev/null | head -5")
run("ls /root/")
run("ls /etc/ssl/kpbl2/ 2>/dev/null || echo no_cert_dir")
run("openssl x509 -in /etc/ssl/kpbl2/fullchain.pem -noout -subject -dates 2>&1 || echo no_cert")
run("which pm2 2>/dev/null && pm2 list 2>&1 | head -15 || echo no_pm2")
run("ss -tlnp | grep -E '9001|443|80' 2>&1")
run("cat /root/.acme.sh/kpbl2.jiuqian2025.com_ecc/kpbl2.jiuqian2025.com.cer 2>/dev/null | head -3 || echo no_acme_cert")
ssh.close()
