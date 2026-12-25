<#
.SYNOPSIS
  把備份還原到暫時資料庫，檢查完整性與上傳檔是否齊全，結束後刪除。不影響正式資料庫。
.EXAMPLE
  .\restore-test.ps1 -BackupFile D:\idinvidal\backup\idinvidal-20270101-030000.bak
#>
param(
    [Parameter(Mandatory)][string]$BackupFile,
    [string]$Server = 'localhost'
)
$ErrorActionPreference = 'Stop'
$BackupFile = [IO.Path]::GetFullPath($BackupFile)
$target = "idinvidal_restoretest_$(Get-Date -Format 'yyyyMMddHHmmss')"
$filesArchive = $BackupFile -replace '\.bak$', '-files.zip'

$connection = New-Object Data.SqlClient.SqlConnection "Server=$Server;Database=master;Integrated Security=True;TrustServerCertificate=True"
$connection.Open()

function Invoke-Query([string]$Sql, [hashtable]$Parameters = @{}) {
    $command = $connection.CreateCommand()
    $command.CommandTimeout = 0
    $command.CommandText = $Sql
    foreach ($key in $Parameters.Keys) { [void]$command.Parameters.AddWithValue($key, $Parameters[$key]) }
    $table = New-Object Data.DataTable
    $reader = $command.ExecuteReader()
    try { $table.Load($reader) } finally { $reader.Close() }
    , $table
}

try {
    $path = (Invoke-Query "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(260)) AS Path").Rows[0].Path
    $files = Invoke-Query 'RESTORE FILELISTONLY FROM DISK = @file' @{ '@file' = $BackupFile }
    $parameters = @{ '@file' = $BackupFile }
    $moves = @()
    foreach ($file in $files.Rows) {
        $i = $moves.Count
        $parameters["@from$i"] = $file.LogicalName
        $parameters["@to$i"] = Join-Path $path "$target-$i$([IO.Path]::GetExtension($file.PhysicalName))"
        $moves += "MOVE @from$i TO @to$i"
    }
    [void](Invoke-Query "RESTORE DATABASE [$target] FROM DISK = @file WITH CHECKSUM, $($moves -join ', ')" $parameters)

    # 資料庫有損壞時會產生錯誤並中止
    [void](Invoke-Query "DBCC CHECKDB ([$target]) WITH NO_INFOMSGS")

    $counts = (Invoke-Query @"
SELECT (SELECT COUNT(*) FROM [$target].dbo.Experience) AS Experiences,
       (SELECT COUNT(*) FROM [$target].dbo.Project) AS Projects,
       (SELECT COUNT(*) FROM [$target].dbo.ProjectDocument) AS Documents
"@).Rows[0]

    $stored = @((Invoke-Query "SELECT StoredName FROM [$target].dbo.ProjectDocument").Rows | ForEach-Object { $_.StoredName })
    $archived = @()
    if (Test-Path $filesArchive) {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip = [IO.Compression.ZipFile]::OpenRead($filesArchive)
        try { $archived = @($zip.Entries | ForEach-Object { $_.Name }) } finally { $zip.Dispose() }
    }
    $missing = @($stored | Where-Object { $archived -notcontains $_ })
    if ($missing.Count) { throw "備份缺少 $($missing.Count) 個上傳檔：$($missing -join '、')" }

    Write-Host "備份可以還原：經歷 $($counts.Experiences) 筆、專案 $($counts.Projects) 筆、文件 $($counts.Documents) 個，檔案齊全。"
}
finally {
    [void](Invoke-Query "IF DB_ID(N'$target') IS NOT NULL DROP DATABASE [$target]")
    $connection.Close()
}
