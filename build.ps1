#Requires -Version 5.1
<#
.SYNOPSIS
    Runs the same gates CI runs.

.DESCRIPTION
    One command, so that "it passes here" and "it passes in CI" are the same check rather than
    two (R-18). Restore in locked mode, build with warnings as errors, tests, layout check.

    Staging a loadable build of the gallery plugin arrives with the gallery itself (phase 2).

.PARAMETER Configuration
    Debug or Release. Defaults to Release, which is what CI builds.

.PARAMETER SkipChecks
    Skips the tests and the format check. For a quick inner loop only; never before a commit.
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [switch]$SkipChecks
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = $PSScriptRoot
$solution = Join-Path $root 'ArsenalUI.slnx'

function Write-Step {
    param([string]$Text)
    Write-Host ''
    Write-Host "==> $Text" -ForegroundColor Cyan
}

function Invoke-Checked {
    param([string]$Description, [scriptblock]$Command)
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$Description failed with exit code $LASTEXITCODE."
    }
}

# The developer-tools switch is invisible in the output folder, so say which build this is first.
if (Test-Path (Join-Path $root 'Directory.Build.local.props')) {
    Write-Host 'Building WITH developer tools (Directory.Build.local.props is present).' -ForegroundColor Yellow
    Write-Host 'That file is git-ignored and CI fails if it is ever committed.' -ForegroundColor Yellow
}
else {
    Write-Host 'Building WITHOUT developer tools. This is what a release contains.' -ForegroundColor Green
}

Write-Step 'Restoring (locked mode, as CI does)'
Invoke-Checked 'Restore' { dotnet restore $solution --locked-mode }

Write-Step "Building ($Configuration)"
Invoke-Checked 'Build' { dotnet build $solution --configuration $Configuration --no-restore }

if (-not $SkipChecks) {
    Write-Step 'Running tests'
    Invoke-Checked 'Tests' { dotnet test $solution --configuration $Configuration --no-build }

    Write-Step 'Checking layout'
    # The whitespace half of C-03; the build above enforces the style and analyser half.
    Invoke-Checked 'Format check' { dotnet format whitespace $solution --verify-no-changes }
}
else {
    Write-Host ''
    Write-Host 'Checks skipped. Do not commit on the strength of this run.' -ForegroundColor Yellow
}

Write-Host ''
Write-Host 'Done.' -ForegroundColor Green
