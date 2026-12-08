# Cria os Docker Secrets e inicializa o Docker Swarm
$ErrorActionPreference = "Stop"

Write-Host "Iniciando Configuracao de Docker Swarm e Secrets..." -ForegroundColor Cyan

function Invoke-Docker {
    param([Parameter(Mandatory)][string[]]$Arguments)

    & docker @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Falha ao executar: docker $($Arguments -join ' ')"
    }
}

$secrets = @{
    "sql_sa_user_name"   = Join-Path $PSScriptRoot "BaseSecretsTxt\secrets_sql_sa_user_name.txt"
    "sql_sa_password"    = Join-Path $PSScriptRoot "BaseSecretsTxt\secrets_sql_sa_password.txt"
    "rabbitmq_user_name" = Join-Path $PSScriptRoot "BaseSecretsTxt\secrets_rabbitmq_user_name.txt"
    "rabbitmq_password"  = Join-Path $PSScriptRoot "BaseSecretsTxt\secrets_rabbitmq_password.txt"
}

foreach ($secret in $secrets.GetEnumerator()) {
    $name = $secret.Key
    $file = $secret.Value
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
        throw "Arquivo de secret nao encontrado: $file. Copie o modelo .txt.example para .txt e preencha o valor local."
    }

    $secretValue = (Get-Content -LiteralPath $file -Raw).Trim()
    if ([string]::IsNullOrWhiteSpace($secretValue) -or $secretValue -match '^CHANGE_ME(?:_|$)') {
        throw "Preencha um valor valido para o secret '$name' em: $file"
    }
}

# VALIDAR DOCKER
if (-not (Get-Command docker -ErrorAction SilentlyContinue))
{
    throw "Docker nao encontrado."
}

docker info | Out-Null

if ($LASTEXITCODE -ne 0)
{
    throw "Docker nao esta disponivel."
}

# VALIDAR SWARM
$swarmStatus = docker info --format '{{.Swarm.LocalNodeState}}'

if ($swarmStatus -eq "inactive")
{
    Write-Host "Docker Swarm nao esta ativo. Inicializando..." -ForegroundColor Yellow

    Invoke-Docker -Arguments @("swarm", "init")

    Write-Host "Docker Swarm inicializado com sucesso." -ForegroundColor Green
}
elseif ($swarmStatus -ne "active")
{
    throw "Docker Swarm em estado invalido: $swarmStatus"
}
else
{
    Write-Host "Docker Swarm ja esta ativo." -ForegroundColor Gray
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
        throw "Arquivo de secret nao encontrado: $file"
    }

    $secretValue = (Get-Content -LiteralPath $file -Raw).Trim()
    if ([string]::IsNullOrWhiteSpace($secretValue))
    {
        throw "Arquivo de secret vazio: $file"
    }
    if ($secretValue -match '^CHANGE_ME(?:_|$)')
    {
        throw "Substitua o valor de exemplo antes de criar o secret '$name': $file"
    }

    Write-Host "Criando Docker Secret '$name'..." -ForegroundColor Green
    Invoke-Docker -Arguments @("secret", "create", $name, $file)
}

Write-Host "Docker Secrets disponiveis:" -ForegroundColor Green
& docker secret ls --format "table {{.Name}}\t{{.CreatedAt}}"
Write-Host "Essa etapa foi concluida com sucesso." -ForegroundColor Green