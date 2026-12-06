# Cria o Docker Secret da Identity
$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

Write-Host "Iniciando Configuracao de Docker Secret Identity..." -ForegroundColor Cyan

$identityApiPath = Join-Path $PSScriptRoot "Identity.API"
$identityKeyPath = Join-Path $PSScriptRoot "development_messaging_identity_api_key.txt"
$rootPath = Split-Path $PSScriptRoot -Parent
$baseSecretsPath = Join-Path $rootPath "BaseInfrastructure\BaseSecretsTxt"
$baseEnvPath = Join-Path $rootPath "BaseInfrastructure\.env"

# CARREGAR .ENV
$environment = @{}
Get-Content -LiteralPath $baseEnvPath | ForEach-Object {
	if ($_ -match '^\s*([^#=]+?)\s*=\s*(.*?)\s*$') {
		$environment[$matches[1]] = $matches[2]
	}
}

$messagingSecretExists = @(
    docker secret ls --format '{{.Name}}' |
    Where-Object { $_ -eq 'messaging_identity_api_key' }
)

if ($messagingSecretExists.Count -eq 0)
{
    Write-Host "Criando Docker Secret 'messaging_identity_api_key'..." -ForegroundColor Green

    $generatedApiKey = (
        [guid]::NewGuid().ToString("N") +
        [guid]::NewGuid().ToString("N")
    )

    $generatedApiKey |
        docker secret create messaging_identity_api_key -

    if ($LASTEXITCODE -ne 0)
    {
        throw "Falha ao criar secret messaging_identity_api_key."
    }

    Write-Host "Docker Secret 'messaging_identity_api_key' criado." -ForegroundColor Green
}
else
{
    Write-Host "Docker Secret 'messaging_identity_api_key' ja existe." -ForegroundColor Yellow
}

# DEFINIR SECRETS
$secrets = @{
    "email_app"             = Join-Path $baseSecretsPath "secrets_email_app.txt"
    "email_app_password"    = Join-Path $baseSecretsPath "secrets_email_app_password.txt"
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

    if ([string]::IsNullOrWhiteSpace((Get-Content -LiteralPath $file -Raw)))
    {
        throw "Arquivo de secret vazio: $file"
    }

    docker secret create $name $file

    if ($LASTEXITCODE -ne 0)
    {
        throw "Falha ao criar secret '$name'"
    }
}

Write-Host "Criando User Secrets no Docker'..." -ForegroundColor Green

$messagingApiKey = (Get-Content $identityKeyPath -Raw).Trim()

$smtpApp         = (Get-Content (Join-Path $baseSecretsPath "secrets_email_app.txt") -Raw).Trim()
$smtpPasswordApp = (Get-Content (Join-Path $baseSecretsPath "secrets_email_app_password.txt") -Raw).Trim()
$sqlUserName     = (Get-Content (Join-Path $baseSecretsPath "secrets_sql_sa_user_name.txt") -Raw).Trim()
$sqlPassword     = (Get-Content (Join-Path $baseSecretsPath "secrets_sql_sa_password.txt") -Raw).Trim()
$jwtKey          = (Get-Content (Join-Path $baseSecretsPath "secrets_jwt_key.txt") -Raw).Trim()
$adminUserName   = (Get-Content (Join-Path $baseSecretsPath "secrets_admin_user_name.txt") -Raw).Trim()
$adminPassword   = (Get-Content (Join-Path $baseSecretsPath "secrets_admin_password.txt") -Raw).Trim()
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

dotnet user-secrets set "Jwt:Key" $jwtKey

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
Write-Host "Essa etapa foi concluida com sucesso." -ForegroundColor Green