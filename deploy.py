# -*- coding: utf-8 -*-
import sys
import io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')

import paramiko
import os

HOST = "111.229.139.80"
USER = "root"
PASS = "Ouxuanze@qq#$@"
LOCAL_SERVER = r"E:\AIProject\DM_ZG\Server"
REMOTE_DIR = "/root/DM_ZG"

def run(ssh, cmd, desc=""):
    print("\n>>> " + (desc or cmd))
    stdin, stdout, stderr = ssh.exec_command(cmd, timeout=60)
    out = stdout.read().decode('utf-8', errors='replace').strip()
    err = stderr.read().decode('utf-8', errors='replace').strip()
    if out: print(out)
    if err: print("[stderr] " + err)
    return out

def upload_dir(sftp, local_dir, remote_dir):
    try:
        sftp.stat(remote_dir)
    except:
        sftp.mkdir(remote_dir)
    for item in os.listdir(local_dir):
        if item in ('node_modules', '.git', '__pycache__', '.env', 'data'):
            continue
        local_path = os.path.join(local_dir, item)
        remote_path = remote_dir + "/" + item
        if os.path.isdir(local_path):
            upload_dir(sftp, local_path, remote_path)
        else:
            print("  upload: " + remote_path)
            sftp.put(local_path, remote_path)

ssh = paramiko.SSHClient()
ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
print("connecting " + HOST + "...")
ssh.connect(HOST, port=22, username=USER, password=PASS, timeout=15)
print("[OK] connected")

run(ssh, "node --version && npm --version", "check node/npm")
run(ssh, "mkdir -p " + REMOTE_DIR + "/Server", "mkdir")

print("\n>>> uploading Server/...")
sftp = ssh.open_sftp()
upload_dir(sftp, LOCAL_SERVER, REMOTE_DIR + "/Server")
sftp.close()
print("[OK] upload done")

run(ssh, "cd " + REMOTE_DIR + "/Server && npm install --production 2>&1", "npm install")
run(ssh, "pm2 --version 2>/dev/null || npm install -g pm2", "pm2 check/install")
run(ssh, "pm2 delete kpbl 2>/dev/null; echo ok", "stop old")
run(ssh, "cd " + REMOTE_DIR + "/Server && pm2 start src/index.js --name kpbl", "pm2 start")
run(ssh, "pm2 save", "pm2 save")
run(ssh, "pm2 list", "pm2 list")
run(ssh, "pm2 logs kpbl --lines 30 --nostream 2>&1", "pm2 logs")

ssh.close()
print("\n[DONE] ws://111.229.139.80:9001")
