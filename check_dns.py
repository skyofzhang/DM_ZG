# -*- coding: utf-8 -*-
import sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
import paramiko

ssh = paramiko.SSHClient()
ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
ssh.connect('111.229.139.80', port=22, username='root', password='Ouxuanze@qq#$@', timeout=15)

def run(cmd):
    _, o, e = ssh.exec_command(cmd, timeout=10)
    print(">>>", cmd)
    print(o.read().decode('utf-8','replace').strip())
    print()

run("nslookup kpbl.jiuqian2025.com 8.8.8.8 2>&1 | tail -8")
run("curl -s https://kpbl.jiuqian2025.com/health 2>/dev/null || echo FAIL")
run("curl -s http://111.229.139.80:9001/health 2>/dev/null || echo FAIL")
ssh.close()
