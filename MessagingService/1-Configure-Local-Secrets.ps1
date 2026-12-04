$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$repositoryRoot = Split-Path $PSScriptRoot -Parent
$workerPath = Join-Path $PSScriptRoot "MessagingService.Worker"
$baseSecretsPath = Join-Path $repositoryRoot "BaseInfrastructure\BaseSecretsTxt"
$identityKeyPath = Join-Path $repositoryRoot "IdentityService\development_messaging_identity_api_key.txt"
$baseEnvPath = Join-Path $repositoryRoot "BaseInfrastructure\.env"

if (-not (Test-Path -LiteralPath $workerPath -PathType Container)) {
	throw "MessagingService.Worker project directory was not found."
}

if (-not (Test-Path -LiteralPath $baseSecretsPath -PathType Container)) {
	throw "BaseInfrastructure BaseSecretsTxt directory was not found."
}

if (-not (Test-Path -LiteralPath $identityKeyPath -PathType Leaf)) {
	throw "Local Identity-to-Messaging API key file was not found. Run the Identity secrets setup first."
}

if (-not (Test-Path -LiteralPath $baseEnvPath -PathType Leaf)) {
	throw "BaseInfrastructure .env file was not found."
}

$environment = @{}
Get-Content -LiteralPath $baseEnvPath | ForEach-Object {
	if ($_ -match '^\s*([^#=]+?)\s*=\s*(.*?)\s*$') {
		$environment[$matches[1]] = $matches[2]
	}
}

function Read-RequiredSecret([string]$name) {
	$path = Join-Path $baseSecretsPath $name
	if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
		throw "Required shared secret file was not found: $name"
	}

	$value = (Get-Content -LiteralPath $path -Raw).Trim()
	if ([string]::IsNullOrWhiteSpace($value)) {
		throw "Required shared secret file is empty: $name"
	}

	return $value
}

function Set-WorkerUserSecret([string]$key, [string]$value) {
	& dotnet user-secrets set $key $value
	if ($LASTEXITCODE -ne 0) {
		throw "Failed to store local user secret '$key'."
	}
}

$sqlHost = $environment["SQL_HOST"]
$rabbitHost = $environment["RABBIT_HOST"]
$rabbitPort = $environment["RABBIT_PORT"]
$identityApiKey = (Get-Content -LiteralPath $identityKeyPath -Raw).Trim()

if ([string]::IsNullOrWhiteSpace($sqlHost) -or
	[string]::IsNullOrWhiteSpace($rabbitHost) -or
	[string]::IsNullOrWhiteSpace($rabbitPort) -or
	[string]::IsNullOrWhiteSpace($identityApiKey)) {
	throw "BaseInfrastructure .env or local Identity API key is incomplete."
}

Push-Location $workerPath
try {
	Set-WorkerUserSecret "SqlServer:Host" $sqlHost
	Set-WorkerUserSecret "SqlServer:Database" "Messaging_Db"
	Set-WorkerUserSecret "SqlServer:UserName" (Read-RequiredSecret "secrets_sql_sa_user_name.txt")
	Set-WorkerUserSecret "SqlServer:Password" (Read-RequiredSecret "secrets_sql_sa_password.txt")

	Set-WorkerUserSecret "RabbitMq:Host" $rabbitHost
	Set-WorkerUserSecret "RabbitMq:Port" $rabbitPort
	Set-WorkerUserSecret "RabbitMq:UserName" (Read-RequiredSecret "secrets_rabbitmq_user_name.txt")
	Set-WorkerUserSecret "RabbitMq:Password" (Read-RequiredSecret "secrets_rabbitmq_password.txt")
	Set-WorkerUserSecret "RabbitMq:QueueName" "email.send"
	Set-WorkerUserSecret "RabbitMq:DeadLetterExchange" "dlx_exchange"
	Set-WorkerUserSecret "RabbitMq:DeadLetterQueue" "email.send_erro"

	Set-WorkerUserSecret "IdentityService:BaseUrl" "https://localhost:44360"
	Set-WorkerUserSecret "IdentityService:ApiKey" $identityApiKey
}
finally {
	Pop-Location
}

Write-Host "MessagingService local user secrets configured successfully." -ForegroundColor Green
