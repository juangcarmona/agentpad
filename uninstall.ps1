# AgentPad one-line uninstaller for Windows:
#   irm https://raw.githubusercontent.com/rickcrawford/agentpad/main/uninstall.ps1 | iex
$ErrorActionPreference = 'Stop'
& {
    if ($PSScriptRoot -and (Test-Path (Join-Path $PSScriptRoot 'scripts\install.ps1')) -and (Test-Path (Join-Path $PSScriptRoot 'hooks\agent-status.ps1'))) {
        & (Join-Path (Join-Path $PSScriptRoot 'scripts') 'install.ps1') -Uninstall @args
        return
    }

    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $ProgressPreference = 'SilentlyContinue'
    $Repo = if ($env:AGENTPAD_REPO) { $env:AGENTPAD_REPO } else { 'rickcrawford/agentpad' }
    $RawUrl = if ($env:AGENTPAD_RAW_URL) { $env:AGENTPAD_RAW_URL } else { "https://raw.githubusercontent.com/$Repo/main" }
    $ScriptText = (Invoke-WebRequest -UseBasicParsing -Uri "$RawUrl/install.ps1").Content
    $Sb = [ScriptBlock]::Create($ScriptText)
    & $Sb -Uninstall @args
} @args
