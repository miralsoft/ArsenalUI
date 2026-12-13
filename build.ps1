#Requires -Version 5.1
<#
.SYNOPSIS
    Runs the same gates CI runs.

.DESCRIPTION
    One command, so that "it passes here" and "it passes in CI" are the same check rather than
    two (R-18). Restore in locked mode, build with warnings as errors, tests, layout check.

.PARAMETER Configuration
    Debug or Release. Defaults to Release, which is what CI builds.

.PARAMETER SkipChecks
    Skips the tests and the format check. For a quick inner loop only; never before a commit.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
#>
[CmdletBinding()]
param (
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [switch]$SkipChecks
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$solution = Join-Path -Path $root -ChildPath 'ArsenalUI.slnx'

function Show-Step {
    <#
    .SYNOPSIS
        Prints a step heading for the person running the build.
    .PARAMETER Text
        The heading.
    .PARAMETER Color
        The console colour.
    .EXAMPLE
        Show-Step -Text 'Building'
    #>
    [CmdletBinding()]
    param (
        [Parameter(Mandatory)]
        [string]$Text,

        [System.ConsoleColor]$Color = [System.ConsoleColor]::Cyan
    )
    Write-Host ''
    Write-Host $Text -ForegroundColor $Color
}

function Invoke-Checked {
    <#
    .SYNOPSIS
        Runs a native command and throws when it exits with a non-zero code.
    .PARAMETER Description
        What the command does, for the error message.
    .PARAMETER Command
        The command to run.
    .EXAMPLE
        Invoke-Checked -Description 'Build' -Command { dotnet build }
    #>
    [CmdletBinding()]
    param (
        [Parameter(Mandatory)]
        [string]$Description,

        [Parameter(Mandatory)]
        [scriptblock]$Command
    )
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$Description failed with exit code $LASTEXITCODE."
    }
}

# The developer-tools switch is invisible in the output folder, so say which build this is first.
if (Test-Path -LiteralPath (Join-Path -Path $root -ChildPath 'Directory.Build.local.props')) {
    Show-Step -Text 'Building WITH developer tools (Directory.Build.local.props is present, never committed).' -Color Yellow
} else {
    Show-Step -Text 'Building WITHOUT developer tools. This is what a release contains.' -Color Green
}

Show-Step -Text '==> Restoring (locked mode, as CI does)'
Invoke-Checked -Description 'Restore' -Command { dotnet restore $solution --locked-mode }

Show-Step -Text "==> Building ($Configuration)"
Invoke-Checked -Description 'Build' -Command { dotnet build $solution --configuration $Configuration --no-restore }

if (-not $SkipChecks) {
    Show-Step -Text '==> Running tests'
    Invoke-Checked -Description 'Tests' -Command { dotnet test $solution --configuration $Configuration --no-build }

    # The whitespace half of C-03; the build above enforces the style and analyser half.
    Show-Step -Text '==> Checking layout'
    Invoke-Checked -Description 'Format check' -Command { dotnet format whitespace $solution --verify-no-changes }
} else {
    Show-Step -Text 'Checks skipped. Do not commit on the strength of this run.' -Color Yellow
}

Show-Step -Text 'Done.' -Color Green
exit 0
