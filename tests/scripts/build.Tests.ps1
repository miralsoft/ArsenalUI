#Requires -Version 5.1
# Tests for build.ps1. They check the script's contract without running the .NET build, which
# the C# tests and CI cover: it parses under the target runtime, it starts the way the PowerShell
# profile requires, and it refuses an unknown configuration before doing anything.

BeforeAll {
    $script:buildScript = Join-Path -Path $PSScriptRoot -ChildPath '..\..\build.ps1'
    $script:tokens = $null
    $script:parseErrors = $null
    $script:ast = [System.Management.Automation.Language.Parser]::ParseFile(
        (Resolve-Path -LiteralPath $script:buildScript).Path, [ref]$script:tokens, [ref]$script:parseErrors)
}

Describe 'build.ps1' {
    It 'parses without errors' {
        $script:parseErrors | Should -BeNullOrEmpty
    }

    It 'declares CmdletBinding and a param block' {
        $script:ast.ParamBlock | Should -Not -BeNullOrEmpty
        $attributes = @($script:ast.ParamBlock.Attributes | ForEach-Object { $_.TypeName.Name })
        $attributes | Should -Contain 'CmdletBinding'
    }

    It 'sets strict mode and stops on errors' {
        $text = $script:ast.Extent.Text
        $text | Should -Match 'Set-StrictMode -Version Latest'
        $text | Should -Match "\`$ErrorActionPreference = 'Stop'"
    }

    It 'ends with an explicit exit' {
        $last = $script:ast.EndBlock.Statements[-1]
        $last.Extent.Text | Should -Match '^exit\b'
    }

    It 'refuses an unknown configuration before running anything' {
        { & $script:buildScript -Configuration 'Nope' } | Should -Throw -ExceptionType ([System.Management.Automation.ParameterBindingException])
    }
}
