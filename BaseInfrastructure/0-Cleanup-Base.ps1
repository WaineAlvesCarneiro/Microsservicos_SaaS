# Remove somente os recursos compartilhados de SQL Server e RabbitMQ.
$ErrorActionPreference = "Stop"

Write-Host "Iniciando limpeza da infraestrutura Base (SQL Server e RabbitMQ)..." -ForegroundColor Cyan

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw "Docker nao encontrado."
}

$swarmState = docker info --format '{{.Swarm.LocalNodeState}}' 2>$null
if ($LASTEXITCODE -ne 0) {
    throw "Docker nao esta disponivel."
}
if ($swarmState -ne "active") {
    Write-Host "Docker Swarm nao esta ativo; nenhum recurso foi alterado." -ForegroundColor Gray
    return
}

# CARREGAR .ENV
$envFile = Join-Path $PSScriptRoot ".env"
$environment = @{}

if (Test-Path $envFile)
{
    Get-Content $envFile | ForEach-Object {
        if ($_ -match '^(.*?)=(.*)$')
        {
            $environment[$matches[1].Trim()] = $matches[2].Trim()
        }
    }
}

$sqlServiceName = if ($environment.ContainsKey("SQL_CONTAINER") -and $environment["SQL_CONTAINER"]) { $environment["SQL_CONTAINER"] } else { "sqlserver2022" }
$rabbitServiceName = if ($environment.ContainsKey("RABBIT_CONTAINER") -and $environment["RABBIT_CONTAINER"]) { $environment["RABBIT_CONTAINER"] } else { "rabbitmq" }
$sqlVolumeName = if ($environment.ContainsKey("SQL_VOLUME") -and $environment["SQL_VOLUME"]) { $environment["SQL_VOLUME"] } else { "sqlserver_data" }
$rabbitVolumeName = if ($environment.ContainsKey("RABBIT_VOLUME") -and $environment["RABBIT_VOLUME"]) { $environment["RABBIT_VOLUME"] } else { "rabbitmq_data" }
$networkBase = if ($environment.ContainsKey("DOCKER_NETWORK") -and $environment["DOCKER_NETWORK"]) { $environment["DOCKER_NETWORK"] } else { "infra_net" }
$networkGateway = if ($environment.ContainsKey("GATEWAY_TRUSTED_NETWORK") -and $environment["GATEWAY_TRUSTED_NETWORK"]) { $environment["GATEWAY_TRUSTED_NETWORK"] } else { "gateway_identity_net" } 

# Remover somente os serviços de infraestrutura compartilhada.
$services = @(
    $sqlServiceName,
    $rabbitServiceName
)

foreach ($svc in $services) {
    $exists = docker service ls --format '{{.Name}}' | Where-Object { $_ -eq $svc }
    if ($exists) {
        Write-Host "Removendo servico '$svc'..." -ForegroundColor Yellow

        docker service rm $svc | Out-Null
        if ($LASTEXITCODE -ne 0) {
            throw "Falha ao remover servico '$svc'."
        }

        Write-Host "Servico '$svc' removido." -ForegroundColor Green
    } else {
        Write-Host "Servico '$svc' nao encontrado. Nenhuma acao necessaria." -ForegroundColor Gray
    }
}

Start-Sleep -Seconds 10

# Remover secrets
$secrets = @(
    "sql_sa_user_name",
    "sql_sa_password",
    "rabbitmq_user_name",
    "rabbitmq_password"
)

foreach ($secret in $secrets) {
    $exists = docker secret ls --format '{{.Name}}' | Where-Object { $_ -eq $secret }
    if ($exists) {
        Write-Host "Removendo secret '$secret'..." -ForegroundColor Yellow

        docker secret rm $secret | Out-Null
        if ($LASTEXITCODE -ne 0) {
            throw "Nao foi possivel remover o secret '$secret'. Confirme que nenhuma aplicacao ainda o utiliza."
        }

        Write-Host "Secret '$secret' removido." -ForegroundColor Green
    } else {
        Write-Host "Secret '$secret' nao encontrado. Nenhuma acao necessaria." -ForegroundColor Gray
    }
}

# Remover volumes (SQL Server e RabbitMQ)
$volumes = @($sqlVolumeName, $rabbitVolumeName)

foreach ($vol in $volumes) {
    $exists = docker volume ls --format '{{.Name}}' | Where-Object { $_ -eq $vol }
    if ($exists) {
        Write-Host "Removendo volume '$vol'..." -ForegroundColor Yellow

        docker volume rm $vol | Out-Null
        if ($LASTEXITCODE -ne 0) {
            throw "Falha ao remover volume '$vol'."
        }

        Write-Host "Volume '$vol' removido." -ForegroundColor Green
    } else {
        Write-Host "Volume '$vol' nao encontrado. Nenhuma acao necessaria." -ForegroundColor Gray
    }
}

# Remover redes overlay encrypted
$networks = @(
    $networkBase, $networkGateway
)

foreach ($network in $networks) {
    $exists = docker network ls --format '{{.Name}}' | Where-Object { $_ -eq $network }

    if ($exists) {
        Write-Host "Removendo rede '$network'..." -ForegroundColor Yellow

        docker network rm $network | Out-Null
        if ($LASTEXITCODE -ne 0) {
            throw "Nao foi possivel remover a rede '$network'. Remova primeiro os servicos que ainda a utilizam."
        }

        Write-Host "Rede '$network' removida." -ForegroundColor Green
    }
    else {
        Write-Host "Rede '$network' nao encontrada." -ForegroundColor Gray
    }
}

Start-Sleep -Seconds 10

Write-Host "Removendo Images rabbitmq-custom:latest..." -ForegroundColor Yellow
if (docker image ls | Select-String "rabbitmq-custom") {
    docker image rm rabbitmq-custom
}

# Removendo builds
Write-Host "Removendo builds BaseInfrastructure..." -ForegroundColor Yellow
$BUILD_ID_INFRA = (docker buildx history ls | Select-String "BaseInfrastructure" | ForEach-Object { ($_ -split '\s+')[0] })
if ($BUILD_ID_INFRA) {
    docker buildx history rm $BUILD_ID_INFRA
}

docker buildx prune -af
docker builder prune -af
# docker system prune -af --volumes

Write-Host "A limpeza da infraestrutura Base foi concluida." -ForegroundColor Green
