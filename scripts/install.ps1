# AgentPad Windows installer: installs PowerShell hook scripts + CLI (no jq needed), wires up
# Claude Code, Codex CLI, Antigravity CLI, and Gemini CLI, and opens AgentPad.lplug4 if bundled.
#
#   powershell -ExecutionPolicy Bypass -File scripts\install.ps1
#   powershell -ExecutionPolicy Bypass -File scripts\install.ps1 -HooksOnly
#   powershell -ExecutionPolicy Bypass -File scripts\install.ps1 -DryRun
#   powershell -ExecutionPolicy Bypass -File scripts\install.ps1 -Uninstall
param(
    [switch]$DryRun,
    [switch]$Uninstall,
    [switch]$HooksOnly
)
$ErrorActionPreference = 'Stop'

$Here = Split-Path -Parent $PSScriptRoot
$BinDir = Join-Path $HOME '.agentboard\bin'
$SlotsDir = Join-Path $HOME '.agentboard\slots'
$HookScript = Join-Path $BinDir 'agent-status.ps1'
$Mark = 'agentboard\bin\agent-status.ps1'

function Write-Config([string]$File, [string]$NewContent) {
    $Old = if (Test-Path $File) { Get-Content -Raw $File } else { '' }
    if ($Old -eq $NewContent) { Write-Host "  unchanged  $File"; return }
    if ($DryRun) { Write-Host "  would update $File"; return }
    $Parent = Split-Path -Parent $File
    if (-not (Test-Path $Parent)) { New-Item -ItemType Directory -Force -Path $Parent | Out-Null }
    if (Test-Path $File) { Copy-Item -Force $File "$File.agentpad.bak" }
    [System.IO.File]::WriteAllText($File, $NewContent, [System.Text.UTF8Encoding]::new($false))
    Write-Host "  updated    $File"
}

function Merge-HooksJson([string]$File, [string]$Tool, [int]$Timeout, [bool]$Named, [string[]]$Events) {
    $Obj = if ((Test-Path $File) -and (Get-Item $File).Length -gt 0) {
        Get-Content -Raw $File | ConvertFrom-Json -AsHashtable
    } else { @{} }
    if (-not $Obj.ContainsKey('hooks') -or -not ($Obj['hooks'] -is [hashtable])) { $Obj['hooks'] = @{} }

    if ($Uninstall) {
        foreach ($k in @($Obj['hooks'].Keys)) {
            $filtered = @($Obj['hooks'][$k] | Where-Object {
                $keep = $true
                if ($_.hooks) {
                    foreach ($h in $_.hooks) { if ($h.command -and ([string]$h.command).Contains('agent-status')) { $keep = $false } }
                }
                $keep
            })
            if ($filtered.Count -eq 0) { $Obj['hooks'].Remove($k) } else { $Obj['hooks'][$k] = $filtered }
        }
        if ($Obj['hooks'].Count -eq 0) { $Obj.Remove('hooks') }
    } else {
        $Cmd = "powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File `"$HookScript`" $Tool"
        foreach ($spec in $Events) {
            $parts = $spec -split ':', 2
            $ev = $parts[0]
            $matcher = if ($parts.Count -gt 1) { $parts[1] } else { $null }
            $existing = if ($Obj['hooks'].ContainsKey($ev)) {
                @($Obj['hooks'][$ev] | Where-Object {
                    $keep = $true
                    if ($_.hooks) {
                        foreach ($h in $_.hooks) { if ($h.command -and ([string]$h.command).Contains('agent-status')) { $keep = $false } }
                    }
                    $keep
                })
            } else { @() }
            $hookDef = @{ type = 'command'; command = $Cmd; timeout = $Timeout }
            if ($Named) { $hookDef['name'] = 'agentpad' }
            $entry = @{ hooks = @($hookDef) }
            if ($matcher) { $entry['matcher'] = $matcher }
            $Obj['hooks'][$ev] = $existing + @($entry)
        }
    }
    Write-Config $File ($Obj | ConvertTo-Json -Depth 10)
}

Write-Host 'Hook scripts'
if (-not $Uninstall -and -not $DryRun) {
    New-Item -ItemType Directory -Force -Path $BinDir, $SlotsDir, (Join-Path $HOME '.agentboard\questions'), (Join-Path $HOME '.agentboard\answers') | Out-Null
    Copy-Item -Force (Join-Path $Here 'hooks\agent-status.ps1') (Join-Path $BinDir 'agent-status.ps1')
    Copy-Item -Force (Join-Path $Here 'hooks\agentpad.ps1') (Join-Path $BinDir 'agentpad.ps1')
    Copy-Item -Force (Join-Path $Here 'hooks\agentpad.cmd') (Join-Path $BinDir 'agentpad.cmd')
    Copy-Item -Force (Join-Path $Here 'hooks\agentpad-mcp.py') (Join-Path $BinDir 'agentpad-mcp.py')
    Write-Host "  installed  $HookScript"
    Write-Host "  installed  $(Join-Path $BinDir 'agentpad.cmd')"
} elseif ($DryRun) {
    Write-Host "  would install scripts into $BinDir"
}

if ((Test-Path (Join-Path $HOME '.claude')) -or (Get-Command claude -ErrorAction SilentlyContinue)) {
    Write-Host 'Claude Code'
    Merge-HooksJson (Join-Path $HOME '.claude\settings.json') 'claude' 5 $false @(
        'SessionStart', 'UserPromptSubmit', 'PreToolUse:*', 'PostToolUseFailure:*',
        'PermissionRequest:*', 'PermissionDenied:*', 'Notification',
        'SubagentStart', 'SubagentStop', 'Stop', 'StopFailure', 'SessionEnd')
}

if ((Test-Path (Join-Path $HOME '.codex')) -or (Get-Command codex -ErrorAction SilentlyContinue)) {
    Write-Host 'Codex CLI'
    Merge-HooksJson (Join-Path $HOME '.codex\hooks.json') 'codex' 5 $false @(
        'SessionStart', 'UserPromptSubmit', 'PreToolUse:*', 'Stop')
}

if ((Test-Path (Join-Path $HOME '.gemini\antigravity-cli')) -or (Get-Command agy -ErrorAction SilentlyContinue)) {
    Write-Host 'Antigravity CLI'
    $f = Join-Path $HOME '.gemini\config\hooks.json'
    $Obj = if ((Test-Path $f) -and (Get-Item $f).Length -gt 0) { Get-Content -Raw $f | ConvertFrom-Json -AsHashtable } else { @{} }
    if ($Uninstall) { $Obj.Remove('agentpad') }
    else {
        $Cmd = "powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File `"$HookScript`" agy"
        $h = @{ type = 'command'; command = $Cmd; timeout = 5 }
        $Obj['agentpad'] = @{
            enabled = $true
            SessionStart = @($h); PreInvocation = @($h); Stop = @($h)
            PreToolUse = @(@{ matcher = '.*'; hooks = @($h) })
        }
    }
    Write-Config $f ($Obj | ConvertTo-Json -Depth 10)
}

if ((Test-Path (Join-Path $HOME '.gemini\settings.json')) -or (Get-Command gemini -ErrorAction SilentlyContinue)) {
    Write-Host 'Gemini CLI'
    Merge-HooksJson (Join-Path $HOME '.gemini\settings.json') 'gemini' 5000 $true @(
        'SessionStart:*', 'BeforeAgent:*', 'BeforeTool:*', 'AfterAgent:*', 'Notification:*', 'SessionEnd:*')
}

$Lplug = Join-Path $Here 'AgentPad.lplug4'
if (-not (Test-Path $Lplug)) { $Lplug = Join-Path $Here 'dist\AgentPad.lplug4' }
if ((Test-Path $Lplug) -and -not $HooksOnly -and -not $Uninstall) {
    Write-Host ''
    Write-Host 'Logi Options+ plugin'
    if ($DryRun) { Write-Host "  would open $Lplug" }
    else { Start-Process $Lplug; Write-Host "  opened     $Lplug" }
}

Write-Host ''
if ($Uninstall) { Write-Host 'AgentPad hooks removed.' }
elseif ($DryRun) { Write-Host 'Dry run: nothing changed.' }
else { Write-Host "Done. Add $BinDir to your PATH to run 'agentpad' from any terminal." }
