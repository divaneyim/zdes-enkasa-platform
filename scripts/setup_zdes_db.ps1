# ==============================================================================
# setup_zdes_db.ps1 - ZDES Bank & Store Veritabanı Kurulum ve Doğrulama
# ==============================================================================
param(
    [string]$ServerInstance = ".\SQLEXPRESS",
    [string]$ScriptPath = "E:\BankaVeEticaret\docs\database_setup_zdes.sql"
)

$ErrorActionPreference = "Stop"

Write-Host "==> [1/3] SQL Server baglantisi kuruluyor ($ServerInstance)..." -ForegroundColor Cyan
$masterConnStr = "Server=$ServerInstance;Database=master;Integrated Security=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($masterConnStr)
$conn.Open()
Write-Host "==> Baglanti acildi. Versiyon: $($conn.ServerVersion)" -ForegroundColor Green

$rawScript = Get-Content -Path $ScriptPath -Raw -Encoding UTF8
$batches = [System.Text.RegularExpressions.Regex]::Split($rawScript, "(?mi)^\s*GO\s*$", [System.Text.RegularExpressions.RegexOptions]::Multiline)

Write-Host "==> [2/3] $($batches.Length) SQL batch isletiliyor..." -ForegroundColor Cyan
$batchIdx = 0
foreach ($b in $batches) {
    $trimmed = $b.Trim()
    if ([string]::IsNullOrWhiteSpace($trimmed)) { continue }
    $batchIdx++
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = $trimmed
    $cmd.CommandTimeout = 120
    $null = $cmd.ExecuteNonQuery()
}
$conn.Close()
Write-Host "==> SQL scripti basariyla yurutuldu!" -ForegroundColor Green

Write-Host "==> [3/3] 'zdes_bank' tablolari ve kayitlari dogrulaniyor..." -ForegroundColor Cyan
$dbConn = New-Object System.Data.SqlClient.SqlConnection("Server=$ServerInstance;Database=zdes_bank;Integrated Security=True;")
$dbConn.Open()

$tables = @(
    "musteriler",
    "personeller",
    "islemler",
    "krediKartlari",
    "bankaKartlari",
    "muhasebe_hesap_plani",
    "muhasebe_fisleri",
    "muhasebe_satirlari",
    "onay_talepleri"
)

Write-Host "`nZDES Bank Tablo ve Kayit Sayilari:" -ForegroundColor Yellow
Write-Host "--------------------------------------------------------" -ForegroundColor DarkGray
foreach ($t in $tables) {
    $c = $dbConn.CreateCommand()
    $c.CommandText = "SELECT COUNT(*) FROM [$t]"
    $cnt = $c.ExecuteScalar()
    Write-Host ("  [+] {0,-25} : {1,4} kayit" -f $t, $cnt) -ForegroundColor Green
}
Write-Host "--------------------------------------------------------" -ForegroundColor DarkGray

$dbConn.Close()
Write-Host "`n>>> ZDES BANK & ZDES STORE VERITABANI TAMAMLANDI! <<<`n" -ForegroundColor Green
