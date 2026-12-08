# Cria o Docker Secret da Identity
$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

Write-Host "Iniciando Configuracao de Docker Secret Identity..." -ForegroundColor Cyan

$identityApiPath = Join-Path $PSScriptRoot "Identity.API"
$identitySecretsPath = Join-Path $PSScriptRoot "SecretsTxt"
$identityKeyPath = Join-Path $identitySecretsPath "secrets_messaging_identity_api_key.txt"
$rootPath = Split-Path $PSScriptRoot -Parent
$baseInfrastructurePath = Join-Path $rootPath "BaseInfrastructure"
$baseSecretsPath = Join-Path $baseInfrastructurePath "BaseSecretsTxt"
$jwtKeysPath = Join-Path $identitySecretsPath "JwtKeys"
$privateKeyPath = Join-Path $jwtKeysPath "jwt_private_key.pem"
$publicKeyPath = Join-Path $jwtKeysPath "jwt_public_key.pem"
$baseEnvPath = Join-Path $baseInfrastructurePath ".env"

foreach ($keyFile in @($privateKeyPath, $publicKeyPath)) {
    if (-not (Test-Path -LiteralPath $keyFile -PathType Leaf)) {
        throw "Arquivo de chave RSA nao encontrado: $keyFile. Execute primeiro 3-Criar-Chaves-Jwt-Rs256.ps1 na pasta IdentityService."
    }
}

if (-not (Test-Path -LiteralPath $baseEnvPath -PathType Leaf)) {
    throw "Arquivo BaseInfrastructure .env nao encontrado: $baseEnvPath"
}

if (-not (Test-Path -LiteralPath $identityKeyPath -PathType Leaf)) {
    $randomBytes = [byte[]]::new(32)
    $randomGenerator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $randomGenerator.GetBytes($randomBytes)
        $generatedApiKey = [Convert]::ToBase64String($randomBytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
        [System.IO.File]::WriteAllText($identityKeyPath, $generatedApiKey, [System.Text.UTF8Encoding]::new($false))
    }
    finally {
        $randomGenerator.Dispose()
        [Array]::Clear($randomBytes, 0, $randomBytes.Length)
    }
}

# CARREGAR .ENV
$environment = @{}
Get-Content -LiteralPath $baseEnvPath | ForEach-Object {
	if ($_ -match '^\s*([^#=]+?)\s*=\s*(.*?)\s*$') {
		$environment[$matches[1]] = $matches[2]
	}
}

# DEFINIR SECRETS
$secrets = @{
    "email_app"                 = Join-Path $identitySecretsPath "secrets_email_app.txt"
    "email_app_password"        = Join-Path $identitySecretsPath "secrets_email_app_password.txt"
    "admin_user_name"           = Join-Path $identitySecretsPath "secrets_admin_user_name.txt"
    "admin_password"            = Join-Path $identitySecretsPath "secrets_admin_password.txt"
    "jwt_private_key"           = $privateKeyPath
    "jwt_public_key"            = $publicKeyPath
    "messaging_identity_api_key" = $identityKeyPath
}

foreach ($secret in $secrets.GetEnumerator()) {
    $file = $secret.Value
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
        throw "Arquivo de secret nao encontrado: $file"
    }
    $value = Get-Content -LiteralPath $file -Raw
    if ([string]::IsNullOrWhiteSpace($value) -or $value.Trim() -match '^CHANGE_ME(?:_|$)') {
        throw "Preencha um valor valido para o secret '$($secret.Key)' em: $file"
    }
}

foreach ($file in @(
    (Join-Path $baseSecretsPath "secrets_sql_sa_user_name.txt"),
    (Join-Path $baseSecretsPath "secrets_sql_sa_password.txt"),
    (Join-Path $baseSecretsPath "secrets_rabbitmq_user_name.txt"),
    (Join-Path $baseSecretsPath "secrets_rabbitmq_password.txt")
)) {
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
        throw "Arquivo de infraestrutura necessario para configurar Identity local nao encontrado: $file"
    }
    $value = (Get-Content -LiteralPath $file -Raw).Trim()
    if ([string]::IsNullOrWhiteSpace($value) -or $value -match '^CHANGE_ME(?:_|$)') {
        throw "Preencha um valor valido no arquivo de infraestrutura: $file"
    }
}

# CRIAR SECRETS
foreach ($secret in $secrets.GetEnumerator())
{
    $name = $secret.Key
    $file = $secret.Value
    $existing = @(
        docker secret ls --format '{{.Name}}' | Where-Object { $_ -eq $name }
    )

    if ($existing.Count -gt 0)
    {
        Write-Host "Docker Secret '$name' ja existe; arquivo nao sera lido novamente." -ForegroundColor Yellow
        continue
    }

    if (-not (Test-Path -LiteralPath $file -PathType Leaf))
    {
        Write-Host "Caminho do arquivo secret '$file'" -ForegroundColor Blue
        throw "Arquivo de secret nao encontrado: $file"
    }

    $secretValue = Get-Content -LiteralPath $file -Raw
    if ([string]::IsNullOrWhiteSpace($secretValue))
    {
        throw "Arquivo de secret vazio: $file"
    }
    if ($secretValue.Trim() -match '^CHANGE_ME(?:_|$)')
    {
        throw "Substitua o valor de exemplo antes de criar o secret '$name': $file"
    }

    docker secret create $name $file

    if ($LASTEXITCODE -ne 0)
    {
        throw "Falha ao criar secret '$name'"
    }
}

Write-Host "Criando User Secrets no Docker'..." -ForegroundColor Green

$messagingApiKey = (Get-Content $identityKeyPath -Raw).Trim()

$smtpApp         = (Get-Content (Join-Path $identitySecretsPath "secrets_email_app.txt") -Raw).Trim()
$smtpPasswordApp = (Get-Content (Join-Path $identitySecretsPath "secrets_email_app_password.txt") -Raw).Trim()
$sqlUserName     = (Get-Content (Join-Path $baseSecretsPath "secrets_sql_sa_user_name.txt") -Raw).Trim()
$sqlPassword     = (Get-Content (Join-Path $baseSecretsPath "secrets_sql_sa_password.txt") -Raw).Trim()
$adminUserName   = (Get-Content (Join-Path $identitySecretsPath "secrets_admin_user_name.txt") -Raw).Trim()
$adminPassword   = (Get-Content (Join-Path $identitySecretsPath "secrets_admin_password.txt") -Raw).Trim()
$rabbitUserName  = (Get-Content (Join-Path $baseSecretsPath "secrets_rabbitmq_user_name.txt") -Raw).Trim()
$rabbitPassword  = (Get-Content (Join-Path $baseSecretsPath "secrets_rabbitmq_password.txt") -Raw).Trim()

Push-Location $identityApiPath

dotnet user-secrets init

dotnet user-secrets set "SqlServer:Host" $environment["SQL_HOST"]
dotnet user-secrets set "SqlServer:Database" $environment["SQL_DATABASE_IDENTITY"]

dotnet user-secrets set "RabbitMq:Host" $environment["RABBIT_HOST"]
dotnet user-secrets set "RabbitMq:Port" $environment["RABBIT_PORT"]

dotnet user-secrets set "Messaging:ApiKey" $messagingApiKey

dotnet user-secrets set "Smtp:Password" $smtpPasswordApp
dotnet user-secrets set "Smtp:Email"    $smtpApp

dotnet user-secrets set "SqlServer:UserName" $sqlUserName
dotnet user-secrets set "SqlServer:Password" $sqlPassword

dotnet user-secrets set "Jwt:PrivateKeyFile" $privateKeyPath
dotnet user-secrets set "Jwt:PublicKeyFile" $publicKeyPath

dotnet user-secrets set "AdminSettings:UserName" $adminUserName
dotnet user-secrets set "AdminSettings:Password" $adminPassword

dotnet user-secrets set "RabbitMq:UserName" $rabbitUserName
dotnet user-secrets set "RabbitMq:Password" $rabbitPassword

dotnet user-secrets set "OwnerCompany:RazaoSocial" $environment["OWNER_COMPANY_RAZAO_SOCIAL"]
dotnet user-secrets set "OwnerCompany:Fantasia" $environment["OWNER_COMPANY_FANTASIA"]
dotnet user-secrets set "OwnerCompany:Cnpj" $environment["OWNER_COMPANY_CNPJ"]
dotnet user-secrets set "OwnerCompany:Nome" $environment["OWNER_COMPANY_NOME"]
dotnet user-secrets set "OwnerCompany:Celular" $environment["OWNER_COMPANY_CELULAR"]

dotnet user-secrets set "OwnerCompany:SmtpHost" $environment["OWNER_COMPANY_SMTP_HOST"]
dotnet user-secrets set "OwnerCompany:SmtpPort" $environment["OWNER_COMPANY_SMTP_PORT"]

dotnet user-secrets set "OwnerCompany:Cep" $environment["OWNER_COMPANY_CEP"]
dotnet user-secrets set "OwnerCompany:Uf" $environment["OWNER_COMPANY_UF"]
dotnet user-secrets set "OwnerCompany:Cidade" $environment["OWNER_COMPANY_CIDADE"]
dotnet user-secrets set "OwnerCompany:Endereco" $environment["OWNER_COMPANY_ENDERECO"]
dotnet user-secrets set "OwnerCompany:Bairro" $environment["OWNER_COMPANY_BAIRRO"]

Pop-Location

Write-Host "Docker Secrets disponiveis:" -ForegroundColor Green
& docker secret ls --format "table {{.Name}}\t{{.CreatedAt}}"
Write-Host "Secrets da IdentityService provisionados com sucesso." -ForegroundColor Green
