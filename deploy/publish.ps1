<#
.SYNOPSIS
  Đóng gói bản triển khai: build giao diện vào wwwroot rồi publish API (Release).
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File deploy\publish.ps1 -Output D:\BravoLms\app
#>
param(
    [Parameter(Mandatory)] [string] $Output,
    [switch] $SkipNpmInstall
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent

function Invoke-Step([string] $name, [scriptblock] $action) {
    Write-Host "== $name"
    & $action
    if ($LASTEXITCODE -ne 0) { throw "$name thất bại (mã $LASTEXITCODE)." }
}

if (-not $SkipNpmInstall) { Invoke-Step 'Cài thư viện giao diện' { npm --prefix "$root\frontend" ci } }
Invoke-Step 'Build giao diện' { npm --prefix "$root\frontend" run build }
Invoke-Step 'Publish API' { dotnet publish "$root\backend\BravoLms.Api" -c Release -o $Output --nologo }

# Tệp chỉ dùng khi phát triển (tự nạp dữ liệu mẫu) không được có trong bản triển khai
Remove-Item "$Output\appsettings.Development.json" -ErrorAction SilentlyContinue
Write-Host "Xong: $Output"
exit 0
