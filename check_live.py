import paramiko
ssh = paramiko.SSHClient()
ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
ssh.connect('111.229.139.80', username='root', password='Ouxuanze@qq#$@')
# 获取最新日志
stdin, stdout, stderr = ssh.exec_command('pm2 logs kpbl --lines 80 --nocolor 2>&1')
print(stdout.read().decode('utf-8', errors='replace'))
ssh.close()
