# -*- coding: utf-8 -*-
import sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
import paramiko

PUSH_SECRET = "qK858kRxeJ8KyLqaLnOoxsYvEJvHahiX"
SERVER_PATH = "/root/DM_ZG/Server"

ssh = paramiko.SSHClient()
ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
ssh.connect('111.229.139.80', port=22, username='root', password='Ouxuanze@qq#$@', timeout=15)
print("[OK] SSH\n")

def run(cmd, timeout=30):
    _, o, e = ssh.exec_command(cmd, timeout=timeout)
    out = o.read().decode('utf-8', 'replace').strip()
    err = e.read().decode('utf-8', 'replace').strip()
    print(f">>> {cmd[:80]}")
    if out: print(out)
    if err and 'Warning' not in err: print('[err]', err[:300])
    print()
    return out

# 查看现有 .env 文件
run(f"cat {SERVER_PATH}/.env 2>/dev/null || echo '(empty)'")

# 写入 .env（保留已有内容，更新或追加 DOUYIN_PUSH_SECRET）
sftp = ssh.open_sftp()
try:
    with sftp.open(f'{SERVER_PATH}/.env', 'r') as f:
        existing = f.read().decode('utf-8')
except Exception:
    existing = ''

# 更新或追加 DOUYIN_PUSH_SECRET
lines = [l for l in existing.splitlines() if not l.startswith('DOUYIN_PUSH_SECRET=')]
lines.append(f'DOUYIN_PUSH_SECRET={PUSH_SECRET}')
new_env = '\n'.join(lines) + '\n'

with sftp.open(f'{SERVER_PATH}/.env', 'w') as f:
    f.write(new_env)
sftp.close()
print(f"[OK] .env 已更新，DOUYIN_PUSH_SECRET 写入完成")

# 重启服务
run("pm2 restart kpbl 2>&1 | tail -5", timeout=30)

import time; time.sleep(3)

# 验证
run("pm2 list 2>&1 | grep kpbl | head -3")
result = run("curl -s http://localhost:9001/health")
print(f"\n服务状态: {result}")
print(f"\n✅ 推送密钥已配置完成")
print(f"   密钥值: {PUSH_SECRET}")

ssh.close()
