param(
	[string]$StackName = "gatewayyarp"
)

$ErrorActionPreference = "Stop"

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

$existingStacks = @(docker stack ls --format '{{.Name}}')
if ($LASTEXITCODE -ne 0) {
	throw "Nao foi possivel listar as stacks Docker."
}
if ($existingStacks -contains $StackName) {
	Write-Host "Removendo stack Gateway '$StackName'..." -ForegroundColor Yellow
	docker stack rm $StackName
	if ($LASTEXITCODE -ne 0) {
		throw "Falha ao remover a stack '$StackName'."
	}
}
else {
	Write-Host "Stack '$StackName' nao encontrada; nenhuma acao necessaria." -ForegroundColor Gray
}

Write-Host "Cleanup do Gateway concluido. O secret compartilhado jwt_public_key e a rede infra_net foram preservados." -ForegroundColor Green
