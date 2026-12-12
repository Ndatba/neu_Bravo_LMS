<#
.SYNOPSIS
  Kiểm tra bản khôi phục (AT-14): DBCC CHECKDB, số dòng từng bảng so với CSDL gốc (nếu còn), và mọi tệp CSDL nhắc tới đều có thật.
  Có -CompareStorage: tệp thiếu ở cả thư mục gốc chỉ bị cảnh báo (đã mất từ trước khi sao lưu), không tính là lỗi khôi phục.
#>
param(
    [string] $Server = '.\SQLEXPRESS',
    [Parameter(Mandatory)] [string] $Database,
    [Parameter(Mandatory)] [string] $StorageRoot,
    [string] $CompareWith,
    [string] $CompareStorage
)
$ErrorActionPreference = 'Stop'
function Get-SqlRows([string] $db, [string] $query) {
    $rows = sqlcmd -S $Server -E -b -r 1 -d $db -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "Truy vấn $db thất bại (mã $LASTEXITCODE)." }
    @($rows | Where-Object { $_ })
}
$failed = $false

Get-SqlRows $Database "DBCC CHECKDB WITH NO_INFOMSGS" | Out-Host
Write-Host 'DBCC CHECKDB: không có lỗi'

$counts = "SELECT t.name, SUM(p.rows) FROM sys.tables t JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0,1) WHERE t.is_ms_shipped = 0 GROUP BY t.name ORDER BY t.name"
$restored = Get-SqlRows $Database $counts
$total = ($restored | ForEach-Object { [long]($_ -split '\|')[1] } | Measure-Object -Sum).Sum
Write-Host "Số bảng: $($restored.Count), tổng số dòng: $total"
if ($CompareWith) {
    $diff = Compare-Object (Get-SqlRows $CompareWith $counts) $restored
    if ($diff) { $failed = $true; Write-Host "KHÁC so với ${CompareWith}:"; $diff | Format-Table | Out-Host }
    else { Write-Host "Số dòng từng bảng khớp $CompareWith" }
}

$paths = Get-SqlRows $Database @"
SELECT FilePath FROM DocumentVersions UNION SELECT ContentPath FROM LearningActivities WHERE ContentPath IS NOT NULL
UNION SELECT FilePath FROM AssignmentSubmissions UNION SELECT AttachmentPath FROM ForumPosts WHERE AttachmentPath IS NOT NULL
"@
$missing = @($paths | Where-Object { -not (Test-Path -LiteralPath (Join-Path $StorageRoot $_)) })
Write-Host "Tệp học liệu: $($paths.Count - $missing.Count)/$($paths.Count) có đủ"
foreach ($m in $missing) {
    if ($CompareStorage -and -not (Test-Path -LiteralPath (Join-Path $CompareStorage $m))) { Write-Host "  CẢNH BÁO: $m không có từ trước khi sao lưu" }
    else { $failed = $true; Write-Host "  THIẾU: $m" }
}

if ($failed) { Write-Host 'KẾT QUẢ: KHÔNG ĐẠT'; exit 1 }
Write-Host 'KẾT QUẢ: ĐẠT'; exit 0
