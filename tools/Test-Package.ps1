#Requires -Version 5.1
<#
.SYNOPSIS
    Checks a built NuGet package against what it may contain.

.DESCRIPTION
    The package is checked as built, not as the project file describes it (D-03): it must carry
    the named assemblies, their XML documentation and the licence texts, no other assembly, and
    no dependency except the ones allowed. Used by CI on every push and by the release workflow
    before it publishes (shared-library blueprint sections 3 and 6).

.PARAMETER Path
    The .nupkg file.

.PARAMETER Assembly
    The assembly file names the package must carry, for example ArsenalUI.dll.

.PARAMETER AllowedDependency
    Package ids the package may depend on; none by default.

.EXAMPLE
    .\tools\Test-Package.ps1 -Path .\out\ArsenalUI.1.1.0.nupkg -Assembly ArsenalUI.dll, ArsenalUI.Core.dll
#>
[CmdletBinding()]
param (
    [Parameter(Mandatory)]
    [string]$Path,

    [Parameter(Mandatory)]
    [string[]]$Assembly,

    [string[]]$AllowedDependency = @()
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Get-PackageProblem {
    <#
    .SYNOPSIS
        Lists what is wrong with a package's entries and manifest; empty when nothing is.
    .PARAMETER Entry
        The paths inside the package.
    .PARAMETER Nuspec
        The package manifest's text.
    .PARAMETER Assembly
        The assemblies it must carry.
    .PARAMETER AllowedDependency
        The package ids it may depend on.
    .EXAMPLE
        Get-PackageProblem -Entry $entries -Nuspec $nuspec -Assembly 'ArsenalUI.dll'
    #>
    [CmdletBinding()]
    [OutputType([string])]
    param (
        [string[]]$Entry,
        [string]$Nuspec,
        [string[]]$Assembly,
        [string[]]$AllowedDependency
    )

    $problems = New-Object System.Collections.Generic.List[string]
    foreach ($name in @('LICENSE', 'COPYING')) {
        if ($Entry -notcontains $name) { $problems.Add("missing $name") }
    }

    foreach ($dll in $Assembly) {
        $xml = [System.IO.Path]::ChangeExtension($dll, '.xml')
        foreach ($file in @($dll, $xml)) {
            if (-not ($Entry | Where-Object { $_ -like "lib/*/$file" })) { $problems.Add("missing $file") }
        }
    }

    foreach ($item in $Entry) {
        if ($item -like '*.dll' -and $Assembly -notcontains [System.IO.Path]::GetFileName($item)) {
            $problems.Add("foreign assembly $item")
        }
    }

    foreach ($match in [regex]::Matches($Nuspec, '<dependency id="([^"]+)"')) {
        if ($AllowedDependency -notcontains $match.Groups[1].Value) {
            $problems.Add("dependency $($match.Groups[1].Value)")
        }
    }

    return $problems.ToArray()
}

# Under powershell -File a list arrives as one comma-separated string.
$Assembly = @($Assembly | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
$AllowedDependency = @($AllowedDependency | ForEach-Object { $_ -split ',' } | Where-Object { $_ })

# When dot-sourced by the tests, only the function is defined.
if ($MyInvocation.InvocationName -eq '.') {
    return
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Path).Path)
try {
    $entries = @($zip.Entries | ForEach-Object { $_.FullName })
    $manifest = $zip.Entries | Where-Object { $_.FullName -like '*.nuspec' } | Select-Object -First 1
    $reader = New-Object System.IO.StreamReader($manifest.Open())
    try {
        $nuspec = $reader.ReadToEnd()
    } finally {
        $reader.Dispose()
    }
} finally {
    $zip.Dispose()
}

$entries | ForEach-Object { Write-Information "  $_" -InformationAction Continue }
$problems = @(Get-PackageProblem -Entry $entries -Nuspec $nuspec -Assembly $Assembly -AllowedDependency $AllowedDependency)
if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Error $_ -ErrorAction Continue }
    exit 1
}

Write-Information "$([System.IO.Path]::GetFileName($Path)): the named assemblies, their documentation and the licence texts, nothing else." -InformationAction Continue
exit 0
