# Run from any folder. This edits the on-disk config only. Restart MiSide to apply.
[CmdletBinding(SupportsShouldProcess)]
param([switch]$UseEnvironmentKey)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$config = Join-Path $root 'MiSide_Dev\BepInEx\config\local.mitaai.probe.cfg'
$previous = Join-Path $root 'local\voice\install-backups\before-0.6.0\local.mitaai.probe.cfg'
$endpoint = 'https://generativelanguage.googleapis.com/v1beta/openai/chat/completions'
$utf8 = [Text.UTF8Encoding]::new($false, $true)

function Get-MitaAiSettings([string[]]$Lines) {
    $section = ''
    $settings = @{}
    for ($i = 0; $i -lt $Lines.Length; $i++) {
        if ($Lines[$i] -match '^\s*\[([^\]]+)\]\s*$') {
            $section = $Matches[1].Trim()
        } elseif ($section -eq 'AI' -and $Lines[$i] -match '^\s*(Provider|EndpointUrl|Model|ApiKey)\s*=\s*(.*)$') {
            $name = $Matches[1]
            if ($settings.ContainsKey($name)) { throw "Duplicate AI setting $name. No changes made." }
            $settings[$name] = @{ Index = $i; Value = $Matches[2].Trim() }
        }
    }
    foreach ($name in 'Provider','EndpointUrl','Model','ApiKey') {
        if (!$settings.ContainsKey($name)) { throw "Missing AI setting $name. No changes made." }
    }
    return $settings
}

$model = 'gemini-3.5-flash-lite'
if ($UseEnvironmentKey) {
    $key = $env:GEMINI_API_KEY
} else {
    $saved = Get-MitaAiSettings ([IO.File]::ReadAllLines($previous, $utf8))
    if ($saved.Provider.Value -ne 'Gemini' -or $saved.EndpointUrl.Value -ne $endpoint -or
        $saved.Model.Value -notmatch '^gemini-[a-z0-9.-]+$') {
        throw 'Unexpected saved Gemini profile. No changes made.'
    }
    $key = $saved.ApiKey.Value
    $model = $saved.Model.Value
}
if ($key -cnotmatch '^(?:AIza|AQ\.)[A-Za-z0-9._-]{20,250}$' -or [string]::IsNullOrWhiteSpace($key)) {
    throw 'No usable Gemini key in the selected source. No changes made.'
}

$original = [IO.File]::ReadAllText($config, $utf8)
$lines = [regex]::Split($original, '(?<=\n)')
$current = Get-MitaAiSettings $lines
$updates = @{ Provider = 'Gemini'; EndpointUrl = $endpoint; Model = $model; ApiKey = $key }
foreach ($name in $updates.Keys) {
    $i = $current[$name].Index
    $ending = [regex]::Match($lines[$i], '\r?\n\z').Value
    $lines[$i] = "$name = " + $updates[$name] + $ending
}
$updated = $lines -join ''
if ($updated -ceq $original) { Write-Output 'Gemini already configured.'; return }
if (!$PSCmdlet.ShouldProcess($config, 'Back up config and switch AI provider to Gemini')) { return }

$dir = Join-Path $root 'local\config-backups'
[void][IO.Directory]::CreateDirectory($dir)
$backup = Join-Path $dir ("before-gemini-" + (Get-Date -Format 'yyyyMMdd-HHmmss-fff') + '.cfg')
$temp = $config + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
try {
    [IO.File]::WriteAllText($temp, $updated, $utf8)
    $check = Get-MitaAiSettings ([IO.File]::ReadAllLines($temp, $utf8))
    foreach ($name in $updates.Keys) {
        if ($check[$name].Value -cne $updates[$name]) { throw 'Config verification failed.' }
    }
    if ([IO.File]::ReadAllText($config, $utf8) -cne $original) { throw 'Config changed during update. Retry.' }
    [IO.File]::Replace($temp, $config, $backup)
    if ([IO.File]::ReadAllText($config, $utf8) -cne $updated) { throw "Check the installed config. Backup at $backup" }
    Write-Output "Gemini configured ($model). Restart MiSide to apply. Private backup at $backup"
} finally {
    if ([IO.File]::Exists($temp)) { [IO.File]::Delete($temp) }
}
