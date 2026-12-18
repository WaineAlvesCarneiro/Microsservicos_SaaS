#Requires -Version 5.1

# [CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = "High")]
param(
    [ValidateRange(0, 300)]
    [int]$WaitSeconds = 10
)

$ErrorActionPreference = "Stop"

#region Configuracao

$repositoryRoot = Split-Path -Path $PSScriptRoot -Parent

$envFilePath = Join-Path $repositoryRoot "BaseInfrastructure\.env"
$jwtKeysPath = Join-Path $PSScriptRoot "JwtKeys"

#endregion

#region Funcoes auxiliares

function Write-Log {
    param(
        [Parameter(Mandatory)]
        [string]$Message,

        [ValidateSet("Info", "Success", "Warning", "Error")]
        [string]$Level = "Info"
    )

    $colors = @{
        Info    = "Cyan"
        Success = "Green"
        Warning = "Yellow"
        Error   = "Red"
    }

    Write-Host $Message -ForegroundColor $colors[$Level]
}

function Wait-BeforeStep {
    param(
        [Parameter(Mandatory)]
        [string]$Reason,

        [int]$Seconds = 10
    )

    if ($Seconds -le 0) {
        return
    }

    Write-Log "Aguardando ${Seconds}s antes de $Reason..." "Warning"
    Start-Sleep -Seconds $Seconds
}

function Invoke-Docker {
    param(
        [Parameter(Mandatory)]
        [string[]]$Arguments
    )

    & docker @Arguments

    if ($LASTEXITCODE -ne 0) {
        throw "Falha ao executar: docker $($Arguments -join ' ')"
    }
}

function Get-DockerResources {
    param(
        [Parameter(Mandatory)]
        [string[]]$Arguments
    )

    $result = @(& docker @Arguments)

    if ($LASTEXITCODE -ne 0) {
        throw "Falha ao consultar recursos Docker: $($Arguments -join ' ')"
    }

    return $result
}

function Test-DockerConnection {

    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
        throw "Docker CLI nao encontrado."
    }

    $null = Get-DockerResources -Arguments @(
        "info",
        "--format",
        "{{.ID}}"
    )

    Write-Log "Conexao com Docker estabelecida." "Success"
}

#endregion

#region Variaveis de ambiente

function Read-EnvironmentFile {
    param(
        [Parameter(Mandatory)]
        [string]$Path
    )

    $environment = @{}

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        Write-Log "Arquivo .env nao encontrado. Utilizando valores padrao." "Warning"
        return $environment
    }

    foreach ($line in Get-Content -LiteralPath $Path) {

        if ($line -match '^\s*([^#=]+?)\s*=\s*(.*?)\s*$') {
            $environment[$matches[1].Trim()] = $matches[2]
        }
    }

    return $environment
}

function Get-EnvValue {
    param(
        [Parameter(Mandatory)]
        [hashtable]$Environment,

        [Parameter(Mandatory)]
        [string]$Name,

        [Parameter(Mandatory)]
        [string]$Default
    )

    if (
        $Environment.ContainsKey($Name) -and
        -not [string]::IsNullOrWhiteSpace($Environment[$Name])
    ) {
        return $Environment[$Name]
    }

    return $Default
}

function Get-DockerConfiguration {
    param(
        [Parameter(Mandatory)]
        [string]$EnvironmentFile
    )

    $environment = Read-EnvironmentFile -Path $EnvironmentFile

    return @{
        SqlService = Get-EnvValue `
            $environment "SQL_CONTAINER" "sqlserver2022"

        RabbitService = Get-EnvValue `
            $environment "RABBIT_CONTAINER" "rabbitmq"

        SqlVolume = Get-EnvValue `
            $environment "SQL_VOLUME" "sqlserver_data"

        RabbitVolume = Get-EnvValue `
            $environment "RABBIT_VOLUME" "rabbitmq_data"

        BaseNetwork = Get-EnvValue `
            $environment "DOCKER_NETWORK" "infra_net"

        GatewayNetwork = Get-EnvValue `
            $environment "GATEWAY_TRUSTED_NETWORK" "gateway_identity_net"

        IdentityApi = Get-EnvValue `
            $environment "API_NAME_IDENTITY" "identity_api"

        MessagingWorker = Get-EnvValue `
            $environment "WORKER_NAME_MESSAGING" "messaging_worker"
    }
}

#endregion

#region Remocao de recursos Docker

function Remove-DockerResources {
    [CmdletBinding(SupportsShouldProcess = $true)]
    param(
        [Parameter(Mandatory)]
        [string]$ResourceType,

        [Parameter(Mandatory)]
        [string[]]$Names,

        [Parameter(Mandatory)]
        [string[]]$ListArguments,

        [Parameter(Mandatory)]
        [string[]]$RemoveArguments
    )

    $existingResources = @(
        Get-DockerResources -Arguments $ListArguments
    )

    foreach ($name in ($Names | Select-Object -Unique)) {

        if ($name -notin $existingResources) {
            Write-Log "$ResourceType '$name' nao encontrado."
            continue
        }

        if (-not $PSCmdlet.ShouldProcess(
            $name,
            "Remover $ResourceType"
        )) {
            continue
        }

        Write-Log "Removendo $ResourceType '$name'..." "Warning"

        Invoke-Docker -Arguments ($RemoveArguments + @($name))

        Write-Log "$ResourceType '$name' removido." "Success"
    }
}

function Remove-DockerStacks {
    [CmdletBinding(SupportsShouldProcess = $true)]
    param(
        [Parameter(Mandatory)]
        [string[]]$Names
    )

    $existingStacks = @(
        Get-DockerResources -Arguments @(
            "stack",
            "ls",
            "--format",
            "{{.Name}}"
        )
    )

    foreach ($name in ($Names | Select-Object -Unique)) {

        if ($name -notin $existingStacks) {
            Write-Log "Stack '$name' nao encontrada."
            continue
        }

        if (-not $PSCmdlet.ShouldProcess(
            $name,
            "Remover stack Docker"
        )) {
            continue
        }

        Write-Log "Removendo stack '$name'..." "Warning"

        Invoke-Docker -Arguments @(
            "stack",
            "rm",
            "--detach=false",
            $name
        )

        Write-Log "Stack '$name' removida." "Success"
    }
}

function Remove-DockerImages {
    [CmdletBinding(SupportsShouldProcess = $true)]
    param(
        [Parameter(Mandatory)]
        [string[]]$Repositories
    )

    $existingImages = @(
        Get-DockerResources -Arguments @(
            "image",
            "ls",
            "--format",
            "{{.Repository}}:{{.Tag}}"
        )
    )

    foreach ($repository in ($Repositories | Select-Object -Unique)) {

        $matchingImages = @(
            $existingImages | Where-Object {
                $_.StartsWith(
                    "${repository}:",
                    [System.StringComparison]::OrdinalIgnoreCase
                )
            }
        )

        if ($matchingImages.Count -eq 0) {
            Write-Log "Imagem '$repository' nao encontrada."
            continue
        }

        foreach ($image in $matchingImages) {

            if (-not $PSCmdlet.ShouldProcess(
                $image,
                "Remover imagem Docker"
            )) {
                continue
            }

            Write-Log "Removendo imagem '$image'..." "Warning"

            Invoke-Docker -Arguments @(
                "image",
                "rm",
                $image
            )

            Write-Log "Imagem '$image' removida." "Success"
        }
    }
}

function Remove-DockerBuildHistories {
    [CmdletBinding(SupportsShouldProcess = $true)]
    param(
        [Parameter(Mandatory)]
        [string[]]$Names
    )

    $historyLines = @(
        Get-DockerResources -Arguments @(
            "buildx",
            "history",
            "ls"
        )
    )

    foreach ($name in ($Names | Select-Object -Unique)) {

        $buildIds = @(
            $historyLines |
                Where-Object { $_ -match [regex]::Escape($name) } |
                ForEach-Object {
                    $trimmed = $_.Trim()
                    if ($trimmed -match '^([A-Za-z0-9_-]+)') {
                        $matches[1]
                    }
                } |
                Select-Object -Unique
        )

        if ($buildIds.Count -eq 0) {
            Write-Log "Historico de build '$name' nao encontrado."
            continue
        }

        foreach ($buildId in $buildIds) {

            if (-not $PSCmdlet.ShouldProcess(
                "$name ($buildId)",
                "Remover historico de build Docker"
            )) {
                continue
            }

            Write-Log "Removendo cache de builds $name ($buildId)..." "Warning"

            Invoke-Docker -Arguments @(
                "buildx",
                "history",
                "rm",
                $buildId
            )

            Write-Log "Historico de build '$name' ($buildId) removido." "Success"
        }
    }
}

#endregion

#region Limpeza de arquivos

function Remove-JwtKeys {
    [CmdletBinding(SupportsShouldProcess = $true)]
    param(
        [Parameter(Mandatory)]
        [string]$Path
    )

    if (-not (Test-Path -LiteralPath $Path)) {
        Write-Log "Diretorio JwtKeys nao encontrado."
        return
    }

    if (-not $PSCmdlet.ShouldProcess(
        $Path,
        "Remover diretorio JwtKeys"
    )) {
        return
    }

    Write-Log "Removendo diretorio JwtKeys..." "Warning"

    Remove-Item `
        -LiteralPath $Path `
        -Recurse `
        -Force

    Write-Log "Diretorio JwtKeys removido." "Success"
}

#endregion

#region Limpeza opcional de cache

function Clear-DockerBuildCache {
    [CmdletBinding(SupportsShouldProcess = $true)]
    param()

    if (-not $PSCmdlet.ShouldProcess(
        "Docker Build Cache",
        "Remover cache de builds nao utilizado nas ultimas 24 horas"
    )) {
        return
    }

    Write-Log "Removendo cache de builds..." "Warning"

    Invoke-Docker -Arguments @(
        "buildx",
        "prune",
        "--force",
        "--filter",
        "until=24h"
    )

    Write-Log "Cache de builds removido." "Success"
}

#endregion

#region Execucao principal

try {
    Write-Log "Iniciando limpeza da infraestrutura"

    # 1. Validar conexao Docker
    Test-DockerConnection

    # 2. Carregar configuracoes
    $config = Get-DockerConfiguration -EnvironmentFile $envFilePath

    # 3. Definir recursos
    $stacks = @("gatewayyarp")

    $services = @(
        $config.SqlService
        $config.RabbitService
        $config.IdentityApi
        $config.MessagingWorker
    )

    $secrets = @(
        "sql_sa_user_name"
        "sql_sa_password"
        "rabbitmq_user_name"
        "rabbitmq_password"
        "email_app"
        "email_app_password"
        "admin_user_name"
        "admin_password"
        "jwt_private_key"
        "jwt_public_key"
        "messaging_identity_api_key"
    )

    $volumes = @(
        $config.SqlVolume
        $config.RabbitVolume
    )

    $networks = @(
        $config.BaseNetwork
        $config.GatewayNetwork
    )

    $images = @(
        "rabbitmq-custom"
        "identityservice"
        "api"
        "worker"
    )

    $buildHistories = @(
        "BaseInfrastructure"
        "IdentityService"
        "MessagingService"
    )

    # 4. Remover stacks
    Write-Log "`n[1/9] Removendo stacks..."
    Remove-DockerStacks -Names $stacks -Confirm:$false

    # 5. Remover servicos
    Write-Log "`n[2/9] Removendo servicos..."
    Remove-DockerResources `
        -ResourceType "servico" `
        -Names $services `
        -ListArguments @("service", "ls", "--format", "{{.Name}}") `
        -RemoveArguments @("service", "rm") `
        -Confirm:$false

    # 6. Remover secrets
    Wait-BeforeStep -Reason "remover secrets" -Seconds $WaitSeconds
    Write-Log "`n[3/9] Removendo secrets..."
    Remove-DockerResources `
        -ResourceType "secret" `
        -Names $secrets `
        -ListArguments @("secret", "ls", "--format", "{{.Name}}") `
        -RemoveArguments @("secret", "rm") `
        -Confirm:$false

    # 7. Remover volumes
    Wait-BeforeStep -Reason "remover volumes" -Seconds $WaitSeconds
    Write-Log "`n[4/9] Removendo volumes..."
    Remove-DockerResources `
        -ResourceType "volume" `
        -Names $volumes `
        -ListArguments @("volume", "ls", "--format", "{{.Name}}") `
        -RemoveArguments @("volume", "rm") `
        -Confirm:$false

    # 8. Remover imagens
    Write-Log "`n[5/9] Removendo imagens..."
    Remove-DockerImages `
        -Repositories $images `
        -Confirm:$false

    # 9. Remover redes
    Wait-BeforeStep -Reason "remover redes" -Seconds $WaitSeconds
    Write-Log "`n[6/9] Removendo redes..."
    Remove-DockerResources `
        -ResourceType "rede" `
        -Names $networks `
        -ListArguments @("network", "ls", "--format", "{{.Name}}") `
        -RemoveArguments @("network", "rm") `
        -Confirm:$false

    # 10. Remover chaves JWT locais
    Write-Log "`n[7/9] Removendo chaves JWT..."
    Remove-JwtKeys -Path $jwtKeysPath -Confirm:$false

    # 11. Limpar historico e cache somente quando solicitado
    Wait-BeforeStep -Reason "limpar cache de builds" -Seconds $WaitSeconds
    Write-Log "`n[8/9] Removendo historicos de build..."
    Remove-DockerBuildHistories -Names $buildHistories -Confirm:$false

    Write-Log "`n[9/9] Limpando cache de builds..."
    Clear-DockerBuildCache -Confirm:$false

    Write-Log "`nLimpeza concluida com sucesso!" "Success"
}
catch {
    Write-Log "`nFalha durante a limpeza!" "Error"
    Write-Log $_.Exception.Message "Error"
    exit 1
}

#endregion