# File: setup-cert.ps1
$computerName = $env:COMPUTERNAME
$certDir = Join-Path $PSScriptRoot "src\HealthServer\Certs"
$pfxPath = Join-Path $certDir "healthserver.pfx"

$cert = New-SelfSignedCertificate `
  -DnsName "localhost", "127.0.0.1", $computerName `
  -CertStoreLocation "cert:\CurrentUser\My" `
  -NotAfter (Get-Date).AddYears(2)

$pwd = ConvertTo-SecureString -String "HealthServer@2026" -Force -AsPlainText
New-Item -ItemType Directory -Force -Path $certDir | Out-Null
Export-PfxCertificate -Cert $cert -FilePath $pfxPath -Password $pwd

Write-Host "Da tao chung chi thanh cong cho may $computerName tai: $pfxPath" -ForegroundColor Green