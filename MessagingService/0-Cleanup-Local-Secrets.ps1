# remove serviços, volumes, secrets e rede overlay
$ErrorActionPreference = "Stop"

Write-Host "Iniciando limpeza do worker..." -ForegroundColor Cyan

# CARREGAR CONFIGURACAO LOCAL, SE DISPONIVEL
$repositoryRoot = Split-Path $PSScriptRoot -Parent
$baseEnvPath = Join-Path $repositoryRoot "BaseInfrastructure\.env"
$environment = @{}
if (Test-Path -LiteralPath $baseEnvPath -PathType Leaf) {
	Get-Content -LiteralPath $baseEnvPath | ForEach-Object {
		if ($_ -match '^\s*([^#=]+?)\s*=\s*(.*?)\s*$') {
			$environment[$matches[1]] = $matches[2]
		}
	}
}

# serviço do worker de mensagens
$messagingWorker = if ($environment.ContainsKey("WORKER_NAME_MESSAGING") -and $environment["WORKER_NAME_MESSAGING"]) { $environment["WORKER_NAME_MESSAGING"] } else { "messaging_worker" }

# Remover serviços
$services = @(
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

Start-Sleep -Seconds 10

# Remover images
Write-Host "Removendo Images MessagingService..." -ForegroundColor Yellow
if (docker image ls | Select-String "worker") {
    docker image rm worker
}
if (docker image ls | Select-String "worker") {
    docker image rm worker
}

# Removendo builds
Write-Host "Removendo builds MessagingService..." -ForegroundColor Yellow
$BUILD_ID_MESSAGING = (docker buildx history ls | Select-String "MessagingService" | ForEach-Object { ($_ -split '\s+')[0] })
if ($BUILD_ID_MESSAGING) {
    docker buildx history rm $BUILD_ID_MESSAGING
}

docker buildx prune -af
docker builder prune -af
# docker system prune -af --volumes

Write-Host "A limpeza do MessagingService foi concluida." -ForegroundColor Green
