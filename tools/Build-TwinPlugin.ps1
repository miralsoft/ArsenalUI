#Requires -Version 5.1
<#
.SYNOPSIS
    Builds the twin plugin of the two-version test.

.DESCRIPTION
    Builds ArsenalUI once more with the version 0.0.9-twin into artifacts\twin\lib, then the twin
    plugin against that copy. Loaded as a dev plugin beside the gallery, which runs on the current
    version, it shows whether each plugin keeps its own copy and its own theme.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Build-TwinPlugin.ps1
#>
[CmdletBinding()]
param ()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$library = Join-Path -Path $root -ChildPath 'artifacts\twin\lib\'
$twin = Join-Path -Path $root -ChildPath 'tests\ArsenalUI.TwinPlugin\ArsenalUI.TwinPlugin.csproj'

& dotnet build (Join-Path -Path $root -ChildPath 'src\ArsenalUI\ArsenalUI.csproj') --configuration Release "-p:Version=0.0.9-twin" "-p:OutDir=$library"
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

& dotnet build $twin --configuration Release
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$plugin = Join-Path -Path $root -ChildPath 'tests\ArsenalUI.TwinPlugin\bin\Release\ArsenalUI.TwinPlugin.dll'
Write-Information "Add as a dev plugin in Dalamud: $plugin" -InformationAction Continue
exit 0
