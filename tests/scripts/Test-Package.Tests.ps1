#Requires -Version 5.1
# The package check must catch what it exists to catch, so it is proven on planted lists (R-20).

BeforeAll {
    . (Join-Path -Path $PSScriptRoot -ChildPath '..\..\tools\Test-Package.ps1') -Path 'unused' -Assembly 'unused'
    $script:clean = @('LICENSE', 'COPYING', 'README.md', 'lib/net10.0-windows7.0/ArsenalUI.dll', 'lib/net10.0-windows7.0/ArsenalUI.xml',
        'lib/net10.0-windows7.0/ArsenalUI.Core.dll', 'lib/net10.0-windows7.0/ArsenalUI.Core.xml')
    $script:assemblies = @('ArsenalUI.dll', 'ArsenalUI.Core.dll')
}

Describe 'Get-PackageProblem' {
    It 'accepts a clean package' {
        Get-PackageProblem -Entry $script:clean -Nuspec '<dependencies />' -Assembly $script:assemblies -AllowedDependency @() | Should -BeNullOrEmpty
    }

    It 'catches a Dalamud assembly' {
        $problems = Get-PackageProblem -Entry ($script:clean + 'lib/net10.0-windows7.0/Dalamud.dll') -Nuspec '' -Assembly $script:assemblies -AllowedDependency @()
        $problems | Should -Contain 'foreign assembly lib/net10.0-windows7.0/Dalamud.dll'
    }

    It 'catches a missing documentation file and a missing licence' {
        $entries = $script:clean | Where-Object { $_ -notlike '*Core.xml' -and $_ -ne 'COPYING' }
        $problems = Get-PackageProblem -Entry $entries -Nuspec '' -Assembly $script:assemblies -AllowedDependency @()
        $problems | Should -Contain 'missing ArsenalUI.Core.xml'
        $problems | Should -Contain 'missing COPYING'
    }

    It 'catches a dependency unless it is allowed' {
        $nuspec = '<dependency id="Dalamud" version="15.0.0" />'
        Get-PackageProblem -Entry $script:clean -Nuspec $nuspec -Assembly $script:assemblies -AllowedDependency @() | Should -Contain 'dependency Dalamud'
        Get-PackageProblem -Entry $script:clean -Nuspec '<dependency id="ArsenalUI" version="0.1.0" />' -Assembly $script:assemblies -AllowedDependency @('ArsenalUI') | Should -BeNullOrEmpty
    }
}
