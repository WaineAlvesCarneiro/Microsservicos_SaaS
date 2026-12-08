$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$repositoryRoot = Split-Path $PSScriptRoot -Parent
$workerPath = Join-Path $PSScriptRoot "MessagingService.Worker"
$identityKeyPath = Join-Path $repositoryRoot "IdentityService\SecretsTxt\secrets_messaging_identity_api_key.txt"
$baseEnvPath = Join-Path $repositoryRoot "BaseInfrastructure\.env"

if (-not (Test-Path -LiteralPath $workerPath -PathType Container))
{
    throw "MessagingService.Worker project directory was not found."
}

if (-not (Test-Path -LiteralPath $identityKeyPath -PathType Leaf))
{
    throw "Local Identity-to-Messaging API key file was not found. Run the Identity secrets setup first."
}

if (-not (Test-Path -LiteralPath $baseEnvPath -PathType Leaf))
{
    throw "BaseInfrastructure .env file was not found."
}

$messagingSecretExists = @(
    docker secret ls --format '{{.Name}}' |
    Where-Object { $_ -eq 'messaging_identity_api_key' }
)

if ($messagingSecretExists.Count -eq 0)
{
    throw "Docker secret 'messaging_identity_api_key' was not found."
}

$environment = @{}

Get-Content -LiteralPath $baseEnvPath | ForEach-Object {

    if ($_ -match '^\s*([^#=]+?)\s*=\s*(.*?)\s*$')
    {
        $environment[$matches[1].Trim()] = $matches[2].Trim()
    }
}

function Set-WorkerUserSecret
{
    param(
        [Parameter(Mandatory)]
        [string]$Key,

        [Parameter(Mandatory)]
        [string]$Value
    )

    if ([string]::IsNullOrWhiteSpace($Value))
    {
        throw "Configuration value for '$Key' is empty."
    }

    & dotnet user-secrets set $Key $Value

    if ($LASTEXITCODE -ne 0)
    {
        throw "Failed to store local user secret '$Key'."
    }
}

Write-Host "Criando User Secrets no Docker'..." -ForegroundColor Green

$identityApiKey = (Get-Content -LiteralPath $identityKeyPath -Raw).Trim()

if ([string]::IsNullOrWhiteSpace($identityApiKey))
{
    throw "Local Identity API key file is empty."
}

Push-Location $workerPath

try
{
    dotnet user-secrets init

    Set-WorkerUserSecret "SqlServer:Host" $environment["SQL_HOST"]
    Set-WorkerUserSecret "SqlServer:Database" $environment["SQL_DATABASE_MESSAGING"]

    Set-WorkerUserSecret "RabbitMq:Host" $environment["RABBIT_HOST"]
    Set-WorkerUserSecret "RabbitMq:Port" $environment["RABBIT_PORT"]

    Set-WorkerUserSecret "RabbitMq:QueueName" $environment["RABBIT_QUEUE_EMAIL"]
    Set-WorkerUserSecret "RabbitMq:DeadLetterExchange" $environment["RABBIT_EXCHANGE_EMAIL"]
    Set-WorkerUserSecret "RabbitMq:DeadLetterQueue" $environment["RABBIT_DEAD_LETTER_QUEUE_EMAIL"]

    Set-WorkerUserSecret "IdentityService:BaseUrl" $environment["IDENTITY_WORKER_BASE_URL"]
    Set-WorkerUserSecret "IdentityService:ApiKey" $identityApiKey
}
finally
{
    Pop-Location
}

Write-Host "MessagingService local user secrets configured successfully." -ForegroundColor Green