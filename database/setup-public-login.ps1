<#
.SYNOPSIS
  建立（或重設）公開 API 使用的唯讀登入 idinvidal_public，並把連線字串存入 User Secrets。
.DESCRIPTION
  只供本機開發使用。密碼為隨機產生，不會顯示，也不會寫入專案檔案。
  執行前請先完成 Migration。可重複執行，每次都會更換密碼。
#>
param(
    [string]$Server = 'LAPTOP-54MC68KJ\SQLEXPRESS',
    [string]$Database = 'idinvidal'
)
$ErrorActionPreference = 'Stop'
$login = 'idinvidal_public'

$bytes = New-Object byte[] 24
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()
$password = [Convert]::ToBase64String($bytes) + 'aA1!'

$connection = New-Object Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True"
$connection.Open()
try {
    $command = $connection.CreateCommand()
    # 密碼只含 Base64 字元與 !，不會有單引號
    $command.CommandText = @"
IF SUSER_ID(N'$login') IS NULL
    CREATE LOGIN [$login] WITH PASSWORD = N'$password', DEFAULT_DATABASE = [$Database];
ELSE
    ALTER LOGIN [$login] WITH PASSWORD = N'$password';

IF USER_ID(N'$login') IS NULL
    CREATE USER [$login] FOR LOGIN [$login];

ALTER ROLE public_reader ADD MEMBER [$login];
"@
    [void]$command.ExecuteNonQuery()
}
finally {
    $connection.Close()
}

$project = Join-Path $PSScriptRoot '..\idinvidal.Server'
$value = "Server=$Server;Database=$Database;User Id=$login;Password=$password;TrustServerCertificate=True"
# 由標準輸入傳入，避免密碼出現在命令列
@{ 'ConnectionStrings:PublicConnection' = $value } | ConvertTo-Json | dotnet user-secrets set --project $project | Out-Null
if ($LASTEXITCODE -ne 0) { throw '寫入 User Secrets 失敗' }

Write-Host "完成：$login 只能讀取 $Database 的 pub schema，連線字串已存入 User Secrets。"
