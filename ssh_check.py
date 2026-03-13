import paramiko
import io
import sys
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
ssh = paramiko.SSHClient()
ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
ssh.connect('111.229.139.80', username='root', password='Ouxuanze@qq#$@')

# Use tail on the actual log file instead of pm2 logs (which streams)
commands = [
    ('PM2 STATUS', 'pm2 status 2>&1 | cat'),
    ('PM2 OUT LOG (last 60 lines)', 'tail -n 60 ~/.pm2/logs/kpbl-out.log 2>&1'),
    ('PM2 ERR LOG (last 60 lines)', 'tail -n 60 ~/.pm2/logs/kpbl-error.log 2>&1'),
]

for label, cmd in commands:
    stdin, stdout, stderr = ssh.exec_command(cmd)
    out = stdout.read().decode('utf-8', errors='replace')
    err = stderr.read().decode('utf-8', errors='replace')
    print(f"\n{'='*10} {label} {'='*10}")
    print(out)
    if err:
        print("STDERR:", err)

ssh.close()
