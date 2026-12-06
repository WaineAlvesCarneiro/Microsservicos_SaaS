# remove serviços, volumes, secrets e rede overlay
$ErrorActionPreference = "Stop"

Write-Host "Iniciando limpeza da infraestrutura..." -ForegroundColor Cyan

# Verifica se o Swarm já está ativo
$swarmState = docker info --format '{{.Swarm.LocalNodeState}}' 2>$null

if ($swarmState -ne "active") {
    Write-Host "Docker Swarm nao esta inicializado. Inicializando..." -ForegroundColor Yellow

    docker swarm init

    if ($LASTEXITCODE -ne 0) {
        throw "Falha ao inicializar o Docker Swarm."
    }

    Write-Host "Docker Swarm inicializado com sucesso." -ForegroundColor Green
}
else {
    Write-Host "Docker Swarm ja esta ativo." -ForegroundColor Green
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
$networkName = if ($environment.ContainsKey("DOCKER_NETWORK") -and $environment["DOCKER_NETWORK"]) { $environment["DOCKER_NETWORK"] } else { "infra_net" }

# secret e serviço da API Identity
$apiIdentity = if ($environment.ContainsKey("API_NAME_IDENTITY") -and $environment["API_NAME_IDENTITY"]) { $environment["API_NAME_IDENTITY"] } else { "identity_api" }
$messagingIdentityApiKey = "messaging_identity_api_key" # secret api key da API Identity
$emailAppPasswordSecret = "email_app_password" # secret senha app do email da API Identity
$emailAppSecret = "email_app"  # secret email app da API Identity

# serviço do worker de mensagens
$messagingWorker = if ($environment.ContainsKey("WORKER_NAME_MESSAGING") -and $environment["WORKER_NAME_MESSAGING"]) { $environment["WORKER_NAME_MESSAGING"] } else { "messaging_worker" }

# Remover serviços (SQL Server e RabbitMQ)
$services = @(
    $sqlServiceName,
    $rabbitServiceName,
    $apiIdentity,
    $messagingWorker
)

foreach ($svc in $services) {
    $exists = docker service ls --format '{{.Name}}' | Where-Object { $_ -eq $svc }
    if ($exists) {
        Write-Host "Removendo servico '$svc'..." -ForegroundColor Yellow

        docker service rm $svc | Out-Null
        
        Write-Host "Servico '$svc' removido." -ForegroundColor Green
    } else {
        Write-Host "Servico '$svc' nao encontrado. Nenhuma acao necessaria." -ForegroundColor Gray
    }
}

# Remover secrets
$secrets = @(
    "sql_sa_user_name",
    "sql_sa_password",
    "jwt_key",
    "admin_user_name",
    "admin_password",
    "rabbitmq_user_name",
    "rabbitmq_password",
    $emailAppSecret, # secret email app da API Identity
    $emailAppPasswordSecret, # secret senha app do email da API Identity
    $messagingIdentityApiKey  # secret api key da API Identity
)

foreach ($secret in $secrets) {
    $exists = docker secret ls --format '{{.Name}}' | Where-Object { $_ -eq $secret }
    if ($exists) {
        Write-Host "Removendo secret '$secret'..." -ForegroundColor Yellow

        docker secret rm $secret | Out-Null

        Write-Host "Secret '$secret' removido." -ForegroundColor Green
    } else {
        Write-Host "Secret '$secret' nao encontrado. Nenhuma acao necessaria." -ForegroundColor Gray
    }
}

Start-Sleep -Seconds 10

# Remover volumes (SQL Server e RabbitMQ)
$volumes = @($sqlVolumeName, $rabbitVolumeName)

foreach ($vol in $volumes) {
    $exists = docker volume ls --format '{{.Name}}' | Where-Object { $_ -eq $vol }
    if ($exists) {
        Write-Host "Removendo volume '$vol'..." -ForegroundColor Yellow

        docker volume rm $vol | Out-Null

        Write-Host "Volume '$vol' removido." -ForegroundColor Green
    } else {
        Write-Host "Volume '$vol' nao encontrado. Nenhuma acao necessaria." -ForegroundColor Gray
    }
}

# Remover rede overlay
$network = $networkName

$exists = docker network ls --format '{{.Name}}' | Where-Object { $_ -eq $network }

if ($exists) {
    Write-Host "Removendo rede '$network'..." -ForegroundColor Yellow

    docker network rm $network | Out-Null

    Write-Host "Rede '$network' removida." -ForegroundColor Green
}
else {
    Write-Host "Rede '$network' nao encontrada." -ForegroundColor Gray
}

# Remover builds de imagens Docker (opcional)
# BaseInfrastructure
Write-Host "Removendo builds BaseInfrastructure..." -ForegroundColor Yellow
$BUILD_ID_INFRA = (docker buildx history ls | Select-String "BaseInfrastructure" | ForEach-Object { ($_ -split '\s+')[0] })
if ($BUILD_ID_INFRA) {
    docker buildx history rm $BUILD_ID_INFRA
}

# Identity Images
Write-Host "Removendo Images IdentityService..." -ForegroundColor Yellow
if (docker image ls | Select-String "identityservice") {
    docker image rm identityservice
}
if (docker image ls | Select-String "api") {
    docker image rm api
}

# IdentityService
Write-Host "Removendo builds IdentityService..." -ForegroundColor Yellow
$BUILD_ID_IDENTITY = (docker buildx history ls | Select-String "IdentityService" | ForEach-Object { ($_ -split '\s+')[0] })
if ($BUILD_ID_IDENTITY) {
    docker buildx history rm $BUILD_ID_IDENTITY
}

# Remover images worker
Write-Host "Removendo Images MessagingService..." -ForegroundColor Yellow
if (docker image ls | Select-String "worker") {
    docker image rm worker
}
if (docker image ls | Select-String "worker") {
    docker image rm worker
}

# MessagingService
Write-Host "Removendo builds MessagingService..." -ForegroundColor Yellow
$BUILD_ID_MESSAGING = (docker buildx history ls | Select-String "MessagingService" | ForEach-Object { ($_ -split '\s+')[0] })
if ($BUILD_ID_MESSAGING) {
    docker buildx history rm $BUILD_ID_MESSAGING
}

docker buildx prune -af
docker builder prune -af
# docker system prune -af --volumes

# docker buildx history ls

Write-Host "Essa etapa foi concluida com sucesso." -ForegroundColor Green
