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
  agentpad ask "<q>" "<A>" "<B>"...       show A-G options on keypad & wait for press
  agentpad confirm "<question>"           1-tap Approve / Reject on keypad
  agentpad mode [mode] [--effort level]   read or set Dialpad steering mode
  agentpad mcp                            run stdio MCP server (requires python)
  agentpad list                           show what's on the pad
  agentpad clear                          remove finished, stopped, and idle agents

Options: --id ID | --tool NAME | --name TITLE | --parent ID | --role TYPE | --progress N | --recommended IDX
"@
}

$hook = Join-Path $PSScriptRoot 'agent-status.ps1'
if (-not (Test-Path $hook)) { $hook = Join-Path $HOME '.agentboard\bin\agent-status.ps1' }
$mcpPy = Join-Path $PSScriptRoot 'agentpad-mcp.py'
if (-not (Test-Path $mcpPy)) { $mcpPy = Join-Path $HOME '.agentboard\bin\agentpad-mcp.py' }
$root = if ($env:AGENTPAD_HOME) { $env:AGENTPAD_HOME } else { Join-Path $HOME '.agentboard' }
$slots = Join-Path $root 'slots'
$qdir = Join-Path $root 'questions'
$adir = Join-Path $root 'answers'
$modeFile = Join-Path $root 'mode.json'
$env:AGENTPAD_CLI = '1'

$cmd = if ($args.Count -gt 0) { [string]$args[0] } else { '' }
$rest = if ($args.Count -gt 1) { $args[1..($args.Count - 1)] } else { @() }

$id = if ($env:AGENTPAD_ID) { $env:AGENTPAD_ID } else { '' }
$tool = if ($env:AGENTPAD_TOOL) { $env:AGENTPAD_TOOL } else { 'agent' }
$name = if ($env:AGENTPAD_NAME) { $env:AGENTPAD_NAME } else { '' }
$parent = if ($env:AGENTPAD_PARENT) { $env:AGENTPAD_PARENT } else { '' }
$role = if ($env:AGENTPAD_ROLE) { $env:AGENTPAD_ROLE } else { '' }
$progress = ''
$rec = ''
$timeout = 300
$effort = ''
$jsonOut = $false
$pos = @()
$runArgs = @()

if ($cmd -eq 'mcp') {
    if (Get-Command python -ErrorAction SilentlyContinue) {
        & python $mcpPy @rest
    } elseif (Get-Command python3 -ErrorAction SilentlyContinue) {
        & python3 $mcpPy @rest
    } elseif (Get-Command py -ErrorAction SilentlyContinue) {
        & py -3 $mcpPy @rest
    } else {
        [Console]::Error.WriteLine('agentpad mcp requires Python 3 on PATH')
        exit 1
    }
    exit $(if ($null -ne $LASTEXITCODE) { $LASTEXITCODE } else { 0 })
}

for ($i = 0; $i -lt $rest.Count; $i++) {
    switch ([string]$rest[$i]) {
        '--id'          { $id = [string]$rest[++$i] }
        '--tool'        { $tool = [string]$rest[++$i] }
        '--name'        { $name = [string]$rest[++$i] }
        '--parent'      { $parent = [string]$rest[++$i] }
        '--role'        { $role = [string]$rest[++$i] }
        '--progress'    { $progress = [string]$rest[++$i] }
        { $_ -in @('--recommended', '-r') } { $rec = [string]$rest[++$i] }
        { $_ -in @('--timeout', '-t') }     { $timeout = [int]$rest[++$i] }
        { $_ -in @('--effort', '-e') }      { $effort = [string]$rest[++$i] }
        '--json'        { $jsonOut = $true }
        '--'            { if ($i + 1 -lt $rest.Count) { $runArgs = $rest[($i + 1)..($rest.Count - 1)] }; break }
        { $_ -in @('-h', '--help') } { Show-Usage; exit 0 }
        default         { $pos += [string]$rest[$i] }
    }
    if ($runArgs.Count -gt 0) { break }
}

$msg = $pos -join ' '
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
    if ($progress -match '^\d+$') { $payload.progress = [int]$progress }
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
    { $_ -in @('wait', 'ask-wait', 'needs-you') } {
        $waitMsg = if ($msg) { $msg } else { 'waiting for you' }
        Send-Hook 'Notification' $waitMsg
    }
    { $_ -in @('done', 'finish', 'finished') } {
        if ($agent) { Send-Hook 'SubagentStop' $msg } else { Send-Hook 'Stop' $msg }
    }
    { $_ -in @('error', 'fail', 'failed') } {
        $errMsg = if ($msg) { $msg } else { 'error' }
        Send-Hook 'StopFailure' $errMsg
    }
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
        $prevEap = $ErrorActionPreference
        $ErrorActionPreference = 'Continue'
        try {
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
        } finally {
            $ErrorActionPreference = $prevEap
        }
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
    { $_ -in @('ask', 'confirm') } {
        $qText = if ($cmd -eq 'confirm') { $msg } elseif ($pos.Count -gt 0) { [string]$pos[0] } else { '' }
        if ($cmd -eq 'confirm' -and -not $qText) { [Console]::Error.WriteLine('usage: agentpad confirm "<question>"'); exit 2 }
        $opts = if ($cmd -eq 'confirm') { @('Approve', 'Reject') } elseif ($pos.Count -gt 1) { $pos[1..($pos.Count - 1)] } else { @() }
        if ($opts.Count -lt 2 -or $opts.Count -gt 7) { [Console]::Error.WriteLine('agentpad ask requires 2..7 options'); exit 2 }
        if ($cmd -eq 'confirm' -and -not $rec) { $rec = '0' }
        New-Item -ItemType Directory -Force -Path $qdir, $adir | Out-Null
        $now = [int64][DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
        $qid = "q-$now-$([Guid]::NewGuid().ToString('N').Substring(0, 8))"
        $qFile = Join-Path $qdir "$qid.json"
        $aFile = Join-Path $adir "$qid.json"
        $qObj = [ordered]@{
            id = $qid; session = $session; tool = $tool
            project = if ($name) { $name } else { Split-Path -Leaf $cwd }
            question = $qText; options = $opts; tty = ''; pid = 0
            ts = $now; expires = $now + $timeout
        }
        if ($rec -match '^\d+$') { $qObj['recommended'] = [int]$rec } elseif ($rec) { $qObj['recommended'] = $rec }
        [System.IO.File]::WriteAllText($qFile, ($qObj | ConvertTo-Json -Compress), [System.Text.UTF8Encoding]::new($false))
        try {
            $deadline = (Get-Date).AddSeconds($timeout)
            while ((Get-Date) -lt $deadline) {
                if (Test-Path $aFile) {
                    $ansRaw = Get-Content -Raw $aFile
                    Remove-Item -Force -ErrorAction SilentlyContinue $aFile, $qFile
                    $ans = $ansRaw | ConvertFrom-Json
                    if ($jsonOut) { Write-Output $ansRaw }
                    if ($ans.cancelled) { exit 130 }
                    if ($cmd -eq 'confirm') { if ($ans.selected_index -eq 0) { exit 0 } else { exit 1 } }
                    if (-not $jsonOut) { Write-Output $ans.selected_option }
                    exit 0
                }
                Start-Sleep -Milliseconds 120
            }
        } finally {
            Remove-Item -Force -ErrorAction SilentlyContinue $qFile
        }
        if ($jsonOut) { Write-Output '{"cancelled":true,"reason":"timeout"}' }
        exit 124
    }
    'mode' {
        New-Item -ItemType Directory -Force -Path $root | Out-Null
        $cur = if (Test-Path $modeFile) { Get-Content -Raw $modeFile | ConvertFrom-Json } else { [pscustomobject]@{ mode = 'standard'; effort = 'balanced' } }
        $newMode = if ($pos.Count -gt 0) { $pos[0] } else { '' }
        if (-not $newMode -and -not $effort) {
            @{ mode = $cur.mode; effort = $cur.effort } | ConvertTo-Json -Compress
        } else {
            $out = @{
                mode = if ($newMode) { $newMode } else { $cur.mode }
                effort = if ($effort) { $effort } else { $cur.effort }
                ts = [int64][DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
            }
            [System.IO.File]::WriteAllText($modeFile, ($out | ConvertTo-Json -Compress), [System.Text.UTF8Encoding]::new($false))
            $out | ConvertTo-Json -Compress
        }
    }
    { $_ -in @('', '-h', '--help', 'help') } { Show-Usage }
    default { [Console]::Error.WriteLine("agentpad: unknown command '$cmd' (try: agentpad --help)"); exit 2 }
}
