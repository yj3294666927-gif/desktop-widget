# 桌面组件 (HUB) 一键零依赖编译脚本
# 直接使用 Windows 系统自带 .NET Framework 4.x (csc.exe)，无需安装 Visual Studio 或任何第三方 SDK
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Stop'

$projDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpfDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF'

if (-not (Test-Path -LiteralPath $csc)) {
    throw "未找到系统自带 .NET Framework 4.x 编译器: $csc"
}

Get-Process -Name 'SubScreenWidget' -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

& $csc /nologo /target:winexe /optimize+ `
  /out:"$projDir\SubScreenWidget.exe" `
  /r:"$wpfDir\PresentationCore.dll" `
  /r:"$wpfDir\PresentationFramework.dll" `
  /r:"$wpfDir\WindowsBase.dll" `
  /r:"System.Xaml.dll" `
  /r:"System.Windows.Forms.dll" `
  /r:"System.Drawing.dll" `
  /r:"System.Web.Extensions.dll" `
  "$projDir\src\SubScreenWidget.cs"

if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码: $LASTEXITCODE"
}

$size = (Get-Item -LiteralPath "$projDir\SubScreenWidget.exe").Length
Write-Host "编译成功！已生成 SubScreenWidget.exe ($size 字节)" -ForegroundColor Green
