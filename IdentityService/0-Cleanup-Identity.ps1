# remove serviços, volumes, secrets e rede overlay
$ErrorActionPreference = "Stop"

Write-Host "Iniciando limpeza da identity..." -ForegroundColor Cyan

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

# serviço API Identity
$apiIdentity = if ($environment.ContainsKey("API_NAME_IDENTITY") -and $environment["API_NAME_IDENTITY"]) { $environment["API_NAME_IDENTITY"] } else { "identity_api" }
$messagingIdentityApiKey = "messaging_identity_api_key"

# 3. Remover serviço Identity
$services = @(
    $apiIdentity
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

# 6. Remover secret
$secrets = @(
    "email_app",
    "email_app_password",
    "admin_user_name",
    "admin_password",
    "jwt_private_key",
    $messagingIdentityApiKey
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

# Identity Images
Write-Host "Removendo Images IdentityService..." -ForegroundColor Yellow
if (docker image ls | Select-String "identityservice") {
    docker image rm identityservice
}
if (docker image ls | Select-String "api") {
    docker image rm api
}

# Removendo builds
Write-Host "Removendo builds IdentityService..." -ForegroundColor Yellow
$BUILD_ID_IDENTITY = (docker buildx history ls | Select-String "IdentityService" | ForEach-Object { ($_ -split '\s+')[0] })
if ($BUILD_ID_IDENTITY) {
    docker buildx history rm $BUILD_ID_IDENTITY
}

docker buildx prune -af
docker builder prune -af
# docker system prune -af --volumes

# remover pasta de chaves JWT
Write-Host "Removendo pasta JwtKeys de chaves JWT..." -ForegroundColor Yellow
Remove-Item -Recurse -Force "JwtKeys" -ErrorAction SilentlyContinue

Write-Host "A limpeza da IdentityService foi concluida." -ForegroundColor Green
