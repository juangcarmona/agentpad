# agentpad.ps1: Windows CLI to put any agent, script, or CI job onto AgentPad.
$ErrorActionPreference = 'Stop'

function Show-Usage {
    @"
agentpad: put any agent, script or job on your AgentPad keypad.

  agentpad working ["what it's doing"]    running (each call counts as activity)
  agentpad wait    ["question for you"]   needs you (amber key, sleeping cat)
  agentpad done    ["summary"]            finished (green key, sparkles)
  agentpad error   ["what went wrong"]    stopped with an error (red key)
  agentpad end                            remove it from the pad
  agentpad run [opts] -- <command...>     wrap a command and stream its status
  agentpad list                           show what's on the pad
  agentpad clear                          remove finished, stopped, and idle agents

Options: --id ID | --tool NAME | --name TITLE | --parent ID | --role TYPE
"@
}

$hook = Join-Path $PSScriptRoot 'agent-status.ps1'
if (-not (Test-Path $hook)) { $hook = Join-Path $HOME '.agentboard\bin\agent-status.ps1' }
$slots = Join-Path $HOME '.agentboard\slots'
$env:AGENTPAD_CLI = '1'

$cmd = if ($args.Count -gt 0) { [string]$args[0] } else { '' }
$rest = if ($args.Count -gt 1) { $args[1..($args.Count - 1)] } else { @() }

$id = if ($env:AGENTPAD_ID) { $env:AGENTPAD_ID } else { '' }
$tool = if ($env:AGENTPAD_TOOL) { $env:AGENTPAD_TOOL } else { 'agent' }
$name = if ($env:AGENTPAD_NAME) { $env:AGENTPAD_NAME } else { '' }
$parent = if ($env:AGENTPAD_PARENT) { $env:AGENTPAD_PARENT } else { '' }
$role = if ($env:AGENTPAD_ROLE) { $env:AGENTPAD_ROLE } else { '' }
$msgParts = @()
$runArgs = @()

for ($i = 0; $i -lt $rest.Count; $i++) {
    switch ([string]$rest[$i]) {
        '--id'     { $id = [string]$rest[++$i] }
        '--tool'   { $tool = [string]$rest[++$i] }
        '--name'   { $name = [string]$rest[++$i] }
        '--parent' { $parent = [string]$rest[++$i] }
        '--role'   { $role = [string]$rest[++$i] }
        '--'       { if ($i + 1 -lt $rest.Count) { $runArgs = $rest[($i + 1)..($rest.Count - 1)] }; break }
        { $_ -in @('-h', '--help') } { Show-Usage; exit 0 }
        default    { $msgParts += [string]$rest[$i] }
    }
    if ($runArgs.Count -gt 0) { break }
}

$msg = $msgParts -join ' '
$cwd = (Get-Location).Path
if (-not $id) { $id = "$tool-$(Split-Path -Leaf $cwd)" }
$session = if ($parent) { $parent } else { $id }
$agent = if ($parent) { $id } else { '' }

function Send-Hook([string]$ev, [string]$m = '', [string]$tn = '') {
    $payload = @{ hook_event_name = $ev; session_id = $session; cwd = $cwd }
    if ($agent) {
        $payload.agent_id = $agent
        $payload.agent_type = if ($role) { $role } else { $agent }
    }
    if ($name) { $payload.project = $name }
    if ($ev -eq 'Notification') { $payload.notification_type = 'agent_needs_input'; $payload.message = $m }
    elseif ($ev -eq 'StopFailure') { $payload.error_type = if ($m) { $m } else { 'error' } }
    elseif ($ev -eq 'PreToolUse') { $payload.tool_name = $tn }
    else { $payload.last_assistant_message = $m }

    $json = $payload | ConvertTo-Json -Compress
    & $hook $tool '' $json
}

switch ($cmd) {
    { $_ -in @('working', 'start', 'running') } {
        if ($agent) { Send-Hook 'SubagentStart' }
        Send-Hook 'PreToolUse' '' $msg
    }
    { $_ -in @('wait', 'ask', 'needs-you') } { Send-Hook 'Notification' (if ($msg) { $msg } else { 'waiting for you' }) }
    { $_ -in @('done', 'finish', 'finished') } {
        if ($agent) { Send-Hook 'SubagentStop' $msg } else { Send-Hook 'Stop' $msg }
    }
    { $_ -in @('error', 'fail', 'failed') } { Send-Hook 'StopFailure' (if ($msg) { $msg } else { 'error' }) }
    { $_ -in @('end', 'stop') } {
        if ($agent) {
            $sSafe = $session -replace '[^A-Za-z0-9_.-]', '_'
            $aSafe = $agent -replace '[^A-Za-z0-9_.-]', '_'
            Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $slots "$sSafe--$aSafe.json")
        } else {
            Send-Hook 'SessionEnd'
        }
    }
    'run' {
        if ($runArgs.Count -eq 0) { [Console]::Error.WriteLine('usage: agentpad run [options] -- <command...>'); exit 2 }
        if (-not $name) { $name = Split-Path -Leaf ([string]$runArgs[0]) }
        $env:AGENTPAD_PID = "$PID"
        if ($agent) { Send-Hook 'SubagentStart' }
        Send-Hook 'PreToolUse' '' ($runArgs -join ' ')
        $exe = [string]$runArgs[0]
        $exeArgs = if ($runArgs.Count -gt 1) { $runArgs[1..($runArgs.Count - 1)] } else { @() }
        $last = 0L
        & $exe @exeArgs 2>&1 | ForEach-Object {
            $line = [string]$_
            Write-Output $line
            $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
            if ($now -gt $last) {
                $last = $now
                $short = if ($line.Length -gt 60) { $line.Substring(0, 60) } else { $line }
                Send-Hook 'PreToolUse' '' $short
            }
        }
        $code = if ($null -ne $LASTEXITCODE) { $LASTEXITCODE } else { 0 }
        $env:AGENTPAD_PID = '0'
        if ($code -eq 0) {
            if ($agent) { Send-Hook 'SubagentStop' "$($runArgs -join ' '): ok" } else { Send-Hook 'Stop' "$($runArgs -join ' '): ok" }
        } else {
            Send-Hook 'StopFailure' "exit $code"
        }
        exit $code
    }
    'list' {
        $files = if (Test-Path $slots) { Get-ChildItem -Path $slots -Filter '*.json' } else { @() }
        if (-not $files -or $files.Count -eq 0) { Write-Output 'nothing on the pad'; exit 0 }
        $files | ForEach-Object { Get-Content -Raw $_.FullName | ConvertFrom-Json } |
            Sort-Object state |
            ForEach-Object {
                $label = if ($_.kind -eq 'subagent') { "  +- $($_.agent_type)" } else { $_.project }
                "{0,-10} {1,-8} {2,-20} {3}" -f $_.state, $_.tool, $label, $_.detail
            }
    }
    'clear' {
        $n = 0
        if (Test-Path $slots) {
            foreach ($f in Get-ChildItem -Path $slots -Filter '*.json') {
                $obj = Get-Content -Raw $f.FullName | ConvertFrom-Json
                if ($obj.state -in @('done', 'idle', 'error')) { Remove-Item -Force $f.FullName; $n++ }
            }
        }
        Write-Output "cleared $n"
    }
    { $_ -in @('', '-h', '--help', 'help') } { Show-Usage }
    default { [Console]::Error.WriteLine("agentpad: unknown command '$cmd' (try: agentpad --help)"); exit 2 }
}
