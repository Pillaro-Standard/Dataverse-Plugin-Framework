[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$SourceRoot,

    [Parameter(Mandatory = $true)]
    [string]$DestinationRoot,

    # The generated Logic project; its Pillaro.Dataverse.PluginFramework version is the one the AI
    # instructions in the template must match.
    [Parameter(Mandatory = $false)]
    [string]$LogicProjectFile
)

$ErrorActionPreference = 'Stop'

function Write-Utf8File {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path,

        [Parameter(Mandatory = $true)]
        [string]$Content
    )

    $normalized = $Content -replace "`r`n|`n|`r", "`r`n"
    $encoding = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($Path, $normalized, $encoding)
}

function Update-TextFile {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path,

        [Parameter(Mandatory = $true)]
        [hashtable[]]$Replacements
    )

    if (-not (Test-Path -LiteralPath $Path)) {
        throw "Template file was not found: $Path"
    }

    $content = Get-Content -LiteralPath $Path -Raw
    foreach ($replacement in $Replacements) {
        $content = $content.Replace($replacement.From, $replacement.To)
    }

    Write-Utf8File -Path $Path -Content $content
}

function Assert-Directory {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path
    )

    if (-not (Test-Path -LiteralPath $Path)) {
        throw "Directory was not found: $Path"
    }
}

Assert-Directory -Path $SourceRoot

if (Test-Path -LiteralPath $DestinationRoot) {
    Remove-Item -LiteralPath $DestinationRoot -Recurse -Force
}

New-Item -ItemType Directory -Path $DestinationRoot -Force | Out-Null
Copy-Item -Path (Join-Path $SourceRoot '*') -Destination $DestinationRoot -Recurse -Force

$iconPath = Join-Path $DestinationRoot 'PillaroLogo128.png'
if (Test-Path -LiteralPath $iconPath) {
    Remove-Item -LiteralPath $iconPath -Force
}

# The shared source is written for the Visual Studio template, where $safeprojectname$ inside a
# subproject is that subproject's own name (Contoso.Crm.Logic) and $ext_safeprojectname$ is the
# solution's. In dotnet new there is one name, the solution's, so the project suffix is added here.
$transformations = @{
    'Logic\README.md' = @(
        @{
            From = '1. Create a new solution from the Visual Studio template.'
            To   = '1. Create a new solution from the dotnet new template.'
        },
        @{
            From = '2. Run **Build > Rebuild Solution**.'
            To   = '2. Run **Build > Rebuild Solution** in Visual Studio, or run `dotnet build` from the terminal in Visual Studio Code.'
        }
    )
    'Logic\Plugins\ExamplePlugin.cs' = @(
        @{
            From = 'using $safeprojectname$.Tasks.Example;'
            To   = 'using $safeprojectname$.Logic.Tasks.Example;'
        },
        @{
            From = 'namespace $safeprojectname$.Plugins;'
            To   = 'namespace $safeprojectname$.Logic.Plugins;'
        }
    )
    'Logic\Plugins\PluginBase.cs' = @(
        @{
            From = 'namespace $safeprojectname$.Plugins;'
            To   = 'namespace $safeprojectname$.Logic.Plugins;'
        },
        @{
            From = '$ext_safeprojectname$'
            To   = '$safeprojectname$'
        }
    )
    'Logic\Tasks\Example\ExampleTask.cs' = @(
        @{
            From = 'namespace $safeprojectname$.Tasks.Example;'
            To   = 'namespace $safeprojectname$.Logic.Tasks.Example;'
        }
    )
    'Tests\TestAutofacModule.cs' = @(
        @{
            From = 'namespace $safeprojectname$;'
            To   = 'namespace $safeprojectname$.Tests;'
        }
    )
    'Tests\Tests\TestBase.cs' = @(
        @{
            From = 'using Pillaro.Dataverse.PluginFramework.Testing.Tests;'
            To   = ('using Pillaro.Dataverse.PluginFramework.Testing.Tests;' + [Environment]::NewLine + 'using $safeprojectname$.Tests;')
        },
        @{
            From = 'namespace $safeprojectname$.Tests;'
            To   = 'namespace $safeprojectname$.Tests.Tests;'
        }
    )
    'Tests\Tests\ConnectionTests.cs' = @(
        @{
            From = 'using Pillaro.Dataverse.PluginFramework.Testing.Tests;'
            To   = ('using Pillaro.Dataverse.PluginFramework.Testing.Tests;' + [Environment]::NewLine + 'using $safeprojectname$.Tests;')
        },
        @{
            From = 'namespace $safeprojectname$.Tests;'
            To   = 'namespace $safeprojectname$.Tests.Tests;'
        }
    )
}

foreach ($relativePath in $transformations.Keys) {
    $fullPath = Join-Path $DestinationRoot $relativePath
    Update-TextFile -Path $fullPath -Replacements $transformations[$relativePath]
}

# The AI instructions are a snapshot of 'pillaro-dv ai-sync' output, rendered with links to the main
# branch. The CLI in the framework package a generated solution uses renders links to its release tag
# (main for a pre-release), and 'ai-sync --check' compares against that. Point the links at the same
# ref here, exactly as AiInstructionRenderer.GitRefFor does, so a fresh solution is up to date.
if ($LogicProjectFile) {
    $logicProject = Get-Content -LiteralPath $LogicProjectFile -Raw
    $versionMatch = [regex]::Match($logicProject, 'Include="Pillaro\.Dataverse\.PluginFramework"\s+Version="([^"]+)"')
    if (-not $versionMatch.Success) {
        throw "No Pillaro.Dataverse.PluginFramework reference was found in $LogicProjectFile."
    }

    $frameworkVersion = $versionMatch.Groups[1].Value
    $gitRef = if ($frameworkVersion -match '^\d+\.\d+\.\d+$' -and $frameworkVersion -ne '1.0.0') { $frameworkVersion } else { 'main' }

    if ($gitRef -ne 'main') {
        $linkPattern = '\]\(https://github\.com/Pillaro-Standard/Dataverse-Plugin-Framework/(blob|tree)/main/'
        $aiFiles = @('AGENTS.md', 'CLAUDE.md') | ForEach-Object { Join-Path $DestinationRoot $_ } | Where-Object { Test-Path -LiteralPath $_ }
        $aiFiles += foreach ($folder in '.pillaro', '.github', '.claude', '.agents') {
            $path = Join-Path $DestinationRoot $folder
            if (Test-Path -LiteralPath $path) {
                Get-ChildItem -LiteralPath $path -Recurse -File -Filter '*.md' | ForEach-Object FullName
            }
        }

        foreach ($file in $aiFiles) {
            $content = [System.IO.File]::ReadAllText($file)
            $stamped = [regex]::Replace($content, $linkPattern, "](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/`$1/$gitRef/")
            if ($stamped -ne $content) {
                [System.IO.File]::WriteAllText($file, $stamped, (New-Object System.Text.UTF8Encoding($false)))
            }
        }
    }

    Write-Host "AI instruction links point at '$gitRef' (framework $frameworkVersion)."
}

Write-Host "Prepared dotnet new template staging folder: $DestinationRoot"
