Start-Sleep -Seconds 30
$f = 'E:\AIProject\DM_ZG\Builds\ZGMX\ZGMX.exe'
if (Test-Path $f) {
    $i = Get-Item $f
    Write-Host ("BUILD OK: " + [math]::Round($i.Length / 1MB, 1) + " MB, Modified: " + $i.LastWriteTime)
} else {
    Write-Host "ZGMX.exe not found yet"
}

# 检查 Editor.log 末尾
$editorLog = "$env:LOCALAPPDATA\Unity\Editor\Editor.log"
if (Test-Path $editorLog) {
    Write-Host "--- Editor.log (last 20 lines) ---"
    Get-Content $editorLog -Tail 20
}
