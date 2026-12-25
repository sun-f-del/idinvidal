<#
.SYNOPSIS
  備份資料庫與上傳的檔案，並刪除過期的備份。
.EXAMPLE
  .\backup.ps1 -StoragePath D:\idinvidal\data -Destination D:\idinvidal\backup
.NOTES
  資料庫備份由 SQL Server 服務寫入，因此 Destination 必須是該服務帳號可寫入的本機目錄。
  SQL Server Express 沒有 Agent，請用 Windows 工作排程器每天執行。
#>
param(
    [Parameter(Mandatory)][string]$StoragePath,
    [Parameter(Mandatory)][string]$Destination,
    [string]$Server = 'localhost',
    [string]$Database = 'idinvidal',
    [int]$RetentionDays = 30
)
$ErrorActionPreference = 'Stop'
$StoragePath = (Resolve-Path $StoragePath).Path
$Destination = (Resolve-Path $Destination).Path
$name = "$Database-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
$databaseFile = Join-Path $Destination "$name.bak"
$filesArchive = Join-Path $Destination "$name-files.zip"

$connection = New-Object Data.SqlClient.SqlConnection "Server=$Server;Database=master;Integrated Security=True;TrustServerCertificate=True"
$connection.Open()
try {
    $command = $connection.CreateCommand()
    $command.CommandTimeout = 0
    $command.CommandText = @'
DECLARE @name sysname = @database;
BACKUP DATABASE @name TO DISK = @file WITH INIT, CHECKSUM;
RESTORE VERIFYONLY FROM DISK = @file WITH CHECKSUM;
'@
    [void]$command.Parameters.AddWithValue('@database', $Database)
    [void]$command.Parameters.AddWithValue('@file', $databaseFile)
    [void]$command.ExecuteNonQuery()
}
finally {
    $connection.Close()
}

# 金鑰綁定本機、日誌不需還原，因此只備份上傳檔
Add-Type -AssemblyName System.IO.Compression.FileSystem
$uploads = Join-Path $StoragePath 'uploads'
if (Test-Path $uploads) {
    [IO.Compression.ZipFile]::CreateFromDirectory($uploads, $filesArchive)
}

# 只刪除本腳本產生的檔案。備份失敗時不會執行到這裡，舊備份會保留
$pattern = '^' + [regex]::Escape($Database) + '-\d{8}-\d{6}(\.bak|-files\.zip)$'
Get-ChildItem $Destination -File |
    Where-Object { $_.Name -match $pattern -and $_.LastWriteTime -lt (Get-Date).AddDays(-$RetentionDays) } |
    Remove-Item -Force

Write-Host "完成：$databaseFile"
