# 冰淇淋怪兽查词机 · Windows 编译脚本
# 用法：在 PowerShell 里运行  powershell -ExecutionPolicy Bypass -File .\build.ps1
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$wpf = Join-Path (Split-Path $csc) 'WPF'
& $csc /nologo /target:winexe /optimize+ /win32icon:cidian.ico /out:Cidian.exe `
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll `
  "/r:$wpf\UIAutomationClient.dll" "/r:$wpf\UIAutomationTypes.dll" "/r:$wpf\System.Speech.dll" `
  Cidian.cs SettingsForm.cs AppSettings.cs PixelBits.cs SenseView.cs
if ($LASTEXITCODE -eq 0) { Write-Host 'OK: Cidian.exe' } else { Write-Host 'Build failed'; exit 1 }
