$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

if ($PSVersionTable.PSVersion -lt [Version]"7.1") {
    throw "Este script requer PowerShell 7.1 ou superior para exportar chaves RSA em formato PEM."
}

$keysPath = Join-Path $PSScriptRoot "JwtKeys"
$privateKeyPath = Join-Path $keysPath "jwt_private_key.pem"
$publicKeyPath = Join-Path $keysPath "jwt_public_key.pem"

if ((Test-Path -LiteralPath $privateKeyPath) -or (Test-Path -LiteralPath $publicKeyPath)) {
	throw "As chaves JWT ja existem em '$keysPath'. Remova-as manualmente somente se a rotacao foi planejada."
}

New-Item -ItemType Directory -Path $keysPath -Force | Out-Null

if ($env:OS -eq "Windows_NT") {
	& icacls $keysPath /inheritance:r /grant:r "$($env:USERNAME):(OI)(CI)F" | Out-Null
	if ($LASTEXITCODE -ne 0) {
		throw "Nao foi possivel restringir as permissoes do diretorio das chaves."
	}
}

$rsa = [System.Security.Cryptography.RSA]::Create(3072)
try {
	$encoding = [System.Text.UTF8Encoding]::new($false)
	[System.IO.File]::WriteAllText($privateKeyPath, $rsa.ExportPkcs8PrivateKeyPem(), $encoding)
	[System.IO.File]::WriteAllText($publicKeyPath, $rsa.ExportSubjectPublicKeyInfoPem(), $encoding)
}
finally {
	$rsa.Dispose()
}

Write-Host "Par de chaves RS256 criado em '$keysPath'." -ForegroundColor Green
Write-Host "Distribua jwt_private_key.pem exclusivamente ao IdentityService." -ForegroundColor Blue
Write-Host "Distribua jwt_public_key.pem aos validadores;" -ForegroundColor Blue
Write-Host "Nunca copie a chave privada." -ForegroundColor Yellow