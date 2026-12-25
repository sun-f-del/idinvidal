<#
.SYNOPSIS
  產生可部署的網站（後端、後台與前台），輸出到 publish 目錄。
.EXAMPLE
  .\deploy\publish.ps1 -SiteUrl https://example.com -ApiUrl http://localhost:5213
.NOTES
  ApiUrl 是前台內容的來源，建置時必須可以連線。網站上線後請填正式網址，才會取得正式內容。
#>
param(
    [Parameter(Mandatory)][string]$SiteUrl,
    [string]$ApiUrl = $SiteUrl,
    [string]$Output = (Join-Path $PSScriptRoot '..\publish')
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$Output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)

# 清空前先確認這是發佈目錄，避免路徑填錯時刪掉其他檔案
if (Test-Path $Output) {
    if ((Get-ChildItem $Output -Force) -and -not (Test-Path (Join-Path $Output 'idinvidal.Server.dll'))) {
        throw "$Output 不是空的，也不是先前的發佈結果，請改用其他目錄。"
    }
    Remove-Item $Output -Recurse -Force
}

$env:SITE_URL = $SiteUrl.TrimEnd('/')
$env:PRERENDER_API_URL = $ApiUrl.TrimEnd('/')
Push-Location (Join-Path $root 'idinvidal.Client')
try {
    npm ci
    if ($LASTEXITCODE -ne 0) { throw 'npm ci 失敗' }
    npm run build:site
    if ($LASTEXITCODE -ne 0) { throw '前台建置失敗' }
}
finally {
    Pop-Location
    Remove-Item Env:SITE_URL, Env:PRERENDER_API_URL
}

dotnet publish (Join-Path $root 'idinvidal.Server') -c Release -o $Output
if ($LASTEXITCODE -ne 0) { throw '後端發佈失敗' }

# Copy-Item 會保留檔案時間，網站以此判斷 HTML 是否為最新內容
Copy-Item (Join-Path $root 'idinvidal.Client\dist\idinvidal-client\browser') (Join-Path $Output 'client') -Recurse

Write-Host "完成：$Output"
