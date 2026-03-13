$f = 'E:\AIProject\DM_ZG\Builds\ZGMX\ZGMX.exe'
$editorLog = "$env:LOCALAPPDATA\Unity\Editor\Editor.log"

# 等待 exe 更新（最多 3 分钟）
$deadline = (Get-Date).AddSeconds(180)
$lastMod = if (Test-Path $f) { (Get-Item $f).LastWriteTime } else { [DateTime]::MinValue }

Write-Host ("Waiting for build... current exe: " + $lastMod)

while ((Get-Date) -lt $deadline) {
    Start-Sleep -Seconds 5
    if (Test-Path $f) {
        $newMod = (Get-Item $f).LastWriteTime
        if ($newMod -gt $lastMod) {
            $sz = [math]::Round((Get-Item $f).Length / 1MB, 1)
            Write-Host ("BUILD COMPLETE: " + $sz + " MB, Modified: " + $newMod)
            break
        }
    }
    Write-Host ("Still waiting... " + ([int]((($deadline) - (Get-Date)).TotalSeconds)) + "s left")
}

# 显示 Editor.log 末尾
if (Test-Path $editorLog) {
    Write-Host "--- Editor.log (last 30 lines) ---"
    Get-Content $editorLog -Tail 30 | Where-Object { $_ -match 'Build|build|error|Error|ZGMX|complete|success|fail' }
}
