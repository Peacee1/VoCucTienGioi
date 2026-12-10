[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateSet('Show', 'Bump', 'Set')]
    [string]$Action = 'Show',

    [ValidateSet('Android', 'iOS', 'Both')]
    [string]$Platform = 'Both',

    [string]$Version,

    [ValidateRange(1, 2100000000)]
    [int]$AndroidCode,

    [ValidateRange(1, 2147483647)]
    [int]$IOSBuild
)

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$settings = Join-Path $project 'ProjectSettings/ProjectSettings.asset'
$contents = [IO.File]::ReadAllText($settings)

if ($Action -ne 'Set' -and (
    $PSBoundParameters.ContainsKey('Version') -or
    $PSBoundParameters.ContainsKey('AndroidCode') -or
    $PSBoundParameters.ContainsKey('IOSBuild'))) {
    throw '-Version, -AndroidCode and -IOSBuild require -Action Set.'
}
if ($Action -eq 'Set' -and $PSBoundParameters.ContainsKey('Platform')) {
    throw 'Use -AndroidCode or -IOSBuild to select the platform with -Action Set.'
}

$fields = @{
    Version = '^(  bundleVersion:[ \t]*)([^\r\n]+)'
    AndroidCode = '^(  AndroidBundleVersionCode:[ \t]*)(\d+)(?=\r?$)'
    IOSBuild = '^(  buildNumber:[ \t]*\r?\n(?:    (?!iPhone:)[^\r\n]*\r?\n)*    iPhone:[ \t]*)(\d+)(?=\r?$)'
}

$current = @{}
foreach ($field in $fields.Keys) {
    $found = [regex]::Matches($contents, $fields[$field], 'Multiline')
    if ($found.Count -ne 1) {
        throw "Expected one $field field in $settings. No settings were written."
    }
    $current[$field] = $found[0].Groups[2].Value.Trim()
}

$next = $current.Clone()
if ($Action -eq 'Bump') {
    if ($Platform -in 'Android', 'Both') {
        $next.AndroidCode = [long]$current.AndroidCode + 1
    }
    if ($Platform -in 'iOS', 'Both') {
        $next.IOSBuild = [long]$current.IOSBuild + 1
    }
}
if ($Action -eq 'Set') {
    if ($PSBoundParameters.ContainsKey('Version')) {
        if ($Version -cnotmatch '^(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){1,2}$') {
            throw 'Enter a version such as 1.1 or 1.1.0.'
        }
        $next.Version = $Version
    }
    if ($PSBoundParameters.ContainsKey('AndroidCode')) { $next.AndroidCode = $AndroidCode }
    if ($PSBoundParameters.ContainsKey('IOSBuild')) { $next.IOSBuild = $IOSBuild }
}

if ([long]$next.AndroidCode -gt 2100000000 -or [long]$next.IOSBuild -gt [int]::MaxValue) {
    throw 'The requested build number exceeds the supported range.'
}
if ([long]$next.AndroidCode -lt [long]$current.AndroidCode -or
    [long]$next.IOSBuild -lt [long]$current.IOSBuild) {
    throw 'Build numbers cannot decrease. No settings were written.'
}

$written = $false
$changed = @($fields.Keys | Where-Object { [string]$current[$_] -cne [string]$next[$_] })
if ($changed.Count -gt 0 -and $PSCmdlet.ShouldProcess($settings, 'Update Unity version settings')) {
    # Unity can overwrite ProjectSettings with the copy held by an open Editor.
    if (Test-Path -LiteralPath (Join-Path $project 'Temp/UnityLockfile')) {
        throw 'Close the Unity Editor for this project before changing version settings.'
    }
    $updated = $contents
    foreach ($field in $changed) {
        $value = [string]$next[$field]
        $updated = [regex]::Replace($updated, $fields[$field], {
            param($match)
            $match.Groups[1].Value + $value
        }, 'Multiline')
    }

    $temporary = Join-Path (Split-Path -Parent $settings) ('.version-' + [guid]::NewGuid().ToString('N') + '.tmp')
    try {
        [IO.File]::WriteAllText($temporary, $updated, [Text.UTF8Encoding]::new($false))
        if ((Test-Path -LiteralPath (Join-Path $project 'Temp/UnityLockfile')) -or
            [IO.File]::ReadAllText($settings) -cne $contents) {
            throw 'Unity opened or ProjectSettings changed during this command. Rerun after closing Unity.'
        }
        [IO.File]::Replace($temporary, $settings, [NullString]::Value)
        $written = $true
    }
    finally {
        if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary }
    }
}

[pscustomobject]@{
    Version = $next.Version
    AndroidVersionCode = [int]$next.AndroidCode
    IOSBuildNumber = [int]$next.IOSBuild
    SettingsWritten = $written
    CloudIOSVariable = 'TUTIEN_IOS_BUILD_NUMBER'
}
