# SubScreenWidget 一键卸载脚本
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$OutputEncoding = [System.Text.Encoding]::UTF8

Write-Host "正在卸载副屏控制悬浮窗..." -ForegroundColor Cyan
Get-Process -Name 'SubScreenWidget' -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 400

Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'SubScreenWidget' -ErrorAction SilentlyContinue
Remove-Item -LiteralPath 'C:\Users\yj329\Desktop\启动副屏悬浮控_SubScreenWidget.bat' -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath 'D:\geminai\04_脚本与工具_Scripts\副屏控制悬浮窗_SubScreenWidget' -Recurse -Force -ErrorAction SilentlyContinue

$baseDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$cmd = "/c timeout /t 2 /nobreak >nul & rmdir /s /q `"$baseDir`""
Start-Process cmd.exe -ArgumentList $cmd -WindowStyle Hidden

Write-Host "已卸载清理干净！" -ForegroundColor Green
Start-Sleep -Seconds 1
