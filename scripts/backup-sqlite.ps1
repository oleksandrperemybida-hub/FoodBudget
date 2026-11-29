param(
    [string]$DbPath = "src\FoodBudget.Web\Data\foodbudget.db",
    [string]$BackupDir = "backups",
    [int]$RetentionDays = 14
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $DbPath)) {
    throw "Database file not found: $DbPath"
}

New-Item -ItemType Directory -Force -Path $BackupDir | Out-Null
$timestamp = (Get-Date).ToUniversalTime().ToString("yyyyMMddTHHmmssZ")
$target = Join-Path $BackupDir "foodbudget-$timestamp.db"

if (Get-Command sqlite3 -ErrorAction SilentlyContinue) {
    sqlite3 $DbPath ".backup '$target'"
} else {
    Copy-Item $DbPath $target -Force
}

$cutoff = (Get-Date).AddDays(-$RetentionDays)
Get-ChildItem -Path $BackupDir -Filter "foodbudget-*.db" | Where-Object { $_.LastWriteTime -lt $cutoff } | Remove-Item -Force

Write-Host "Backup created: $target"
