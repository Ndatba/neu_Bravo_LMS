<#
.SYNOPSIS
  Sao lưu CSDL và tệp học liệu (NFR-R02). Đặt lịch hằng ngày bằng Task Scheduler (xem docs/huong-dan-cai-dat.md).
.DESCRIPTION
  1. BACKUP DATABASE có CHECKSUM, rồi RESTORE VERIFYONLY để chắc chắn tệp đọc lại được.
  2. Chép thêm tệp học liệu mới sang <StorageBackup>. Tên tệp là ngẫu nhiên và không bị ghi đè, nên một bản chép dồn
     dùng được cho mọi bản .bak. Chép SAU khi sao lưu CSDL: tệp nào CSDL nhắc tới thì đã có trong bản chép.
  3. Xóa .bak cũ hơn KeepDays ngày (chỉ khi bản mới thành công).
  Mã thoát 0 = thành công; khác 0 = thất bại (Task Scheduler ghi nhận lỗi).
.NOTES
  BackupDir là thư mục trên máy chủ SQL Server; tài khoản dịch vụ SQL Server cần quyền ghi vào đó.
#>
param(
    [string] $Server = '.\SQLEXPRESS',
    [Parameter(Mandatory)] [string] $Database,
    [Parameter(Mandatory)] [string] $BackupDir,
    [Parameter(Mandatory)] [string] $StorageRoot,
    [Parameter(Mandatory)] [string] $StorageBackup,
    [int] $KeepDays = 14
)
$ErrorActionPreference = 'Stop'

function Invoke-Sql([string] $query) {
    sqlcmd -S $Server -E -b -r 1 -Q $query
    if ($LASTEXITCODE -ne 0) { throw "Lệnh SQL thất bại (mã $LASTEXITCODE)." }
}

try {
    if ($Database -notmatch '^[A-Za-z0-9_]+$') { throw "Tên CSDL không hợp lệ: $Database" }
    if (-not (Test-Path $StorageRoot)) { throw "Không thấy thư mục học liệu: $StorageRoot" }
    $file = Join-Path $BackupDir ("{0}_{1}.bak" -f $Database, (Get-Date -Format 'yyyyMMdd_HHmmss'))
    $sqlFile = $file.Replace("'", "''")

    Invoke-Sql "BACKUP DATABASE [$Database] TO DISK = N'$sqlFile' WITH CHECKSUM, INIT, NAME = N'$Database hằng ngày'"
    Invoke-Sql "RESTORE VERIFYONLY FROM DISK = N'$sqlFile' WITH CHECKSUM"

    # /E: gồm thư mục con; không dùng /MIR để tệp đã xóa ở bản chạy vẫn còn cho các .bak cũ. Robocopy: mã >= 8 là lỗi.
    robocopy $StorageRoot $StorageBackup /E /R:2 /W:5 /NP /NFL /NDL /NJH | Out-Host
    if ($LASTEXITCODE -ge 8) { throw "Chép tệp học liệu thất bại (robocopy mã $LASTEXITCODE)." }

    Get-ChildItem $BackupDir -Filter "${Database}_*.bak" -ErrorAction SilentlyContinue |
        Where-Object { $_.LastWriteTime -lt (Get-Date).AddDays(-$KeepDays) } | Remove-Item -Force
    Write-Host "Sao lưu thành công: $file"
    exit 0
}
catch {
    Write-Host "SAO LƯU THẤT BẠI: $($_.Exception.Message)"
    exit 1
}
