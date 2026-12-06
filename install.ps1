# AgentPad one-line installer for Windows:
#   irm https://raw.githubusercontent.com/rickcrawford/agentpad/main/install.ps1 | iex
$ErrorActionPreference = 'Stop'
& {
    if ($PSScriptRoot -and (Test-Path (Join-Path $PSScriptRoot 'scripts\install.ps1')) -and (Test-Path (Join-Path $PSScriptRoot 'hooks\agent-status.ps1'))) {
        & (Join-Path (Join-Path $PSScriptRoot 'scripts') 'install.ps1') -WithMcp @args
        return
    }

    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $ProgressPreference = 'SilentlyContinue'
    $Repo = if ($env:AGENTPAD_REPO) { $env:AGENTPAD_REPO } else { 'rickcrawford/agentpad' }
    $BaseUrl = if ($env:AGENTPAD_RELEASE_URL) { $env:AGENTPAD_RELEASE_URL } else { "https://github.com/$Repo/releases/latest/download" }
    $HomeDir = if ($env:AGENTPAD_HOME_ROOT) { $env:AGENTPAD_HOME_ROOT } else { $HOME }
    $Dest = Join-Path (Join-Path $HomeDir '.agentboard') 'release'
    $TmpDir = Join-Path ([System.IO.Path]::GetTempPath()) ('agentpad-install-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force -Path $TmpDir, $Dest | Out-Null

    try {
        $ZipPath = Join-Path $TmpDir 'agentpad-windows.zip'
        $SumsPath = Join-Path $TmpDir 'SHA256SUMS'
        Write-Host "==> Downloading AgentPad release..."
        Invoke-WebRequest -UseBasicParsing -Uri "$BaseUrl/agentpad-windows.zip" -OutFile $ZipPath
        Invoke-WebRequest -UseBasicParsing -Uri "$BaseUrl/SHA256SUMS" -OutFile $SumsPath

        $Expected = $null
        foreach ($line in (Get-Content $SumsPath)) {
            if ($line -match '^([0-9a-fA-F]{64})\s+\*?agentpad-windows\.zip\s*$') {
                $Expected = $Matches[1].ToLowerInvariant()
                break
            }
        }
        if (-not $Expected) { throw 'Could not find checksum for agentpad-windows.zip in SHA256SUMS' }
        $Actual = (Get-FileHash -Algorithm SHA256 -Path $ZipPath).Hash.ToLowerInvariant()
        if ($Actual -ne $Expected) { throw "Checksum mismatch for agentpad-windows.zip (expected $Expected, got $Actual)" }

        $StageExtract = Join-Path $TmpDir 'extracted'
        Expand-Archive -Path $ZipPath -DestinationPath $StageExtract -Force
        $Inner = Get-ChildItem -Path $StageExtract -Directory | Select-Object -First 1
        $CurrentDir = Join-Path $Dest 'current'
        if (Test-Path $CurrentDir) { Remove-Item -Recurse -Force $CurrentDir }
        Move-Item -Path $Inner.FullName -Destination $CurrentDir

        & (Join-Path (Join-Path $CurrentDir 'scripts') 'install.ps1') -WithMcp @args
    } finally {
        Remove-Item -Recurse -Force -ErrorAction SilentlyContinue $TmpDir
    }
} @args
