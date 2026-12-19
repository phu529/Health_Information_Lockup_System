# File: setup-cert.ps1
# Dung local:  .\setup-cert.ps1
# Dung Azure:  .\setup-cert.ps1 -DnsName "health-nhom5.southeastasia.cloudapp.azure.com" -Password "MatKhauManhCuaBan"
param(
  [string]$DnsName = "",
  [string]$Password = "HealthServer@2026"
)

$computerName = $env:COMPUTERNAME
$certDir = Join-Path $PSScriptRoot "src\HealthServer\Certs"
$pfxPath = Join-Path $certDir "healthserver.pfx"

$sanNames = [System.Collections.Generic.List[string]]::new()
$sanNames.Add("localhost")
$sanNames.Add("127.0.0.1")
if (-not [string]::IsNullOrWhiteSpace($computerName) -and -not $sanNames.Contains($computerName)) {
  $sanNames.Add($computerName)
}
if (-not [string]::IsNullOrWhiteSpace($DnsName)) {
  $cleanDns = $DnsName.Trim()
  if (-not $sanNames.Contains($cleanDns)) {
    $sanNames.Add($cleanDns)
  }
}

$cert = New-SelfSignedCertificate `
  -DnsName $sanNames.ToArray() `
  -CertStoreLocation "cert:\CurrentUser\My" `
  -NotAfter (Get-Date).AddYears(2)

$pwd = ConvertTo-SecureString -String $Password -Force -AsPlainText
New-Item -ItemType Directory -Force -Path $certDir | Out-Null
Export-PfxCertificate -Cert $cert -FilePath $pfxPath -Password $pwd | Out-Null

$sha256 = [System.Security.Cryptography.SHA256]::Create()
try {
  $thumbSha256 = ([System.BitConverter]::ToString($sha256.ComputeHash($cert.RawData))).Replace("-", "")
}
finally {
  $sha256.Dispose()
}

Write-Host "Da tao chung chi thanh cong!" -ForegroundColor Green
Write-Host "  File PFX : $pfxPath"
Write-Host "  DNS/SAN  : $($sanNames -join ', ')"
Write-Host "  SHA-256  : $thumbSha256" -ForegroundColor Cyan
Write-Host "Neu dung Azure, ghi vao appsettings.json muc Tls:CertPassword dung mat khau da dat,"
Write-Host "va dan SHA-256 vao dong 'thumbprint=...' cua file server.txt tren may Client (neu muon ghim cert)."