# remove serviços, secrets
$ErrorActionPreference = "Stop"

Write-Host "Iniciando limpeza..." -ForegroundColor Cyan

# CARREGAR .ENV
$envFile = Join-Path $PSScriptRoot ".env"
$configuration = @{}

if (Test-Path $envFile)
{
    Get-Content $envFile | ForEach-Object {
        if ($_ -match '^(.*?)=(.*)$')
        {
            $configuration[$matches[1].Trim()] = $matches[2].Trim()
        }
    }
}

$api = if ($configuration.ContainsKey("API_NAME") -and $configuration["API_NAME"]) { $configuration["API_NAME"] } else { "identity" }

# 3. Remover serviço
$services = @($api)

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

# 6. Remover secrets
$secrets = @(
    "secrets_email_app_password"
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

# docker image api

docker image rm api -f | Out-Null

# 7. Remover binários e arquivos temporários bin e obj da solution IdentityService
$PSScriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
Get-ChildItem . -Recurse -Directory | Where-Object { $_.Name -in @('bin','obj') } | Remove-Item -Recurse -Force

Write-Host "Essa etapa foi concluida com sucesso." -ForegroundColor Green
