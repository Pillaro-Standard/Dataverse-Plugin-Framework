<#
.SYNOPSIS
    Writes the skills and rules into the agent plugin in plugin/, so the plugin contains everything
    it asks an agent to follow.

.DESCRIPTION
    The sources are the ones 'pillaro-dv ai-sync' ships to solutions: ai/, docs/ai/,
    .github/instructions/ and selected examples. Every skill gets its own copies in its references/
    folder: an agent may read a skill's own folder, but has to ask before it reads anything else in the
    plugin. Links between the files point at those copies. A link to anything the skill does not contain
    becomes plain text: an installed plugin must not send an agent to instructions outside it.

    plugin/plugin.json (the Agent Plugins format, read by VS Code and Copilot) is written from
    plugin/.claude-plugin/plugin.json (read by Claude), so the two never differ.

    Written by hand, never touched here: plugin/README.md, plugin/PRIVACY.md, plugin/.claude-plugin/
    and plugin/skills/dataverse-plugin-framework/SKILL.md.

    The result is committed. Run this script after changing a source, and commit the result.

.PARAMETER Check
    Change nothing; fail when the plugin is out of date (used by the PR build).
#>
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$plugin = Join-Path $root 'plugin'
$utf8 = New-Object System.Text.UTF8Encoding($false)
$examples = 'examples/Pillaro.Dataverse.PluginFramework.Examples.'

function Read-Source([string]$path) {
    return [System.IO.File]::ReadAllText((Join-Path $root $path), $utf8).TrimStart([char]0xFEFF).Replace("`r`n", "`n")
}

# Claude's plugin directory does not accept a file named AGENTS.md or CLAUDE.md in a plugin.
$rulesFile = 'references/framework-rules.md'

# Source file in this repository -> file in the skill.
$common = [ordered]@{
    'ai/entry/AGENTS.md'           = $rulesFile
    'ai/project-setup.md'          = 'references/project-setup.md'
    'docs/ai/analysis-workflow.md' = 'references/analysis-workflow.md'
}
foreach ($file in Get-ChildItem (Join-Path $root 'docs/ai/rules') -Filter '*.md') {
    $common["docs/ai/rules/$($file.Name)"] = "references/rules/$($file.Name)"
}

$plan = [ordered]@{ 'ai/skills/dataverse-plugin-plan/SKILL.md' = 'SKILL.md' }
$build = [ordered]@{ 'ai/skills/dataverse-plugin-build/SKILL.md' = 'SKILL.md' }
foreach ($source in $common.Keys) {
    $plan[$source] = $common[$source]
    $build[$source] = $common[$source]
}
$build['docs/ai/verify.md'] = 'references/verify.md'
foreach ($file in Get-ChildItem (Join-Path $root '.github/instructions') -Filter '*.instructions.md') {
    $build[".github/instructions/$($file.Name)"] = "references/instructions/$($file.Name)"
}
foreach ($file in 'Logic/Tasks/Contact/ValidateNames.cs', 'Logic/Tasks/Contact/RecordJobTitleChange.cs',
    'Logic/Tasks/Contact/ArchiveDeletedContact.cs', 'Logic/Plugins/ContactPlugin.cs',
    'Tests/Tests/Contact/ArchiveDeletedContactTests.cs', 'Tests/Tests/Contact/ValidateNamesTests.cs',
    'Tests/Data/Repositories/ContactRepository.cs') {
    # Markdown with a code block: the directory does not accept code in any other file.
    $build["$examples$file"] = "references/examples/$(Split-Path -Leaf $file).md"
}

$skills = [ordered]@{
    'dataverse-plugin-framework' = [ordered]@{ 'ai/entry/AGENTS.md' = $rulesFile }
    'dataverse-plugin-plan'      = $plan
    'dataverse-plugin-build'     = $build
}

# Links that name a file differently, and links to a folder.
function Get-LinkTarget($map, [string]$source) {
    if ($map.Contains($source)) { return $map[$source] }
    $folder = @{ 'docs/ai/rules/' = 'references/rules/'; '.github/instructions/' = 'references/instructions/' }[$source]
    if ($folder -and @($map.Values | Where-Object { $_.StartsWith($folder) }).Count -gt 0) { return $folder }
    $alias = @{ 'AGENTS.md' = 'ai/entry/AGENTS.md'; '.github/project-setup.md' = 'ai/project-setup.md' }[$source]
    if ($alias) { return $map[$alias] }
    return $null
}

function Resolve-Link([string]$sourcePath, [string]$link) {
    $segments = New-Object System.Collections.Generic.List[string]
    $folder = $sourcePath.Split('/')
    for ($i = 0; $i -lt $folder.Length - 1; $i++) { $segments.Add($folder[$i]) }
    foreach ($segment in $link.Split('/')) {
        if ($segment -eq '' -or $segment -eq '.') { continue }
        if ($segment -eq '..') {
            if ($segments.Count -eq 0) { return $null }
            $segments.RemoveAt($segments.Count - 1)
        }
        else { $segments.Add($segment) }
    }
    $resolved = $segments -join '/'
    if ($link.EndsWith('/')) { $resolved += '/' }
    return $resolved
}

function Convert-Link($map, [string]$sourcePath, [string]$targetPath, [string]$text, [string]$url) {
    if ($url.StartsWith('#')) { return "[$text]($url)" }
    if ($url -match '^[a-z]+:') { return $text }

    $path, $anchor = $url -split '#', 2
    $target = Get-LinkTarget $map (Resolve-Link $sourcePath $path)
    if (-not $target) { return $text }

    $up = '../' * ($targetPath.Split('/').Length - 1)
    $relative = "$up$target"
    if ($target -eq $rulesFile) { $text = $text.Replace('AGENTS.md', 'framework-rules.md') }
    if ($anchor) { $relative += "#$anchor" }
    return "[$text]($relative)"
}

# Claude Code keeps an installed plugin outside the project, where it asks before it reads a file, and without an answer
# the skill works without its rules. The directory accepts only a plain Read here, not one limited to a path.
$allowedTools = 'allowed-tools: Read'
$header = '<!-- Generated by scripts/Update-AgentPlugin.ps1 from the framework repository. Do not edit. -->'
$codeIntro = "Example from the Pillaro Dataverse Plugin Framework. Copy the code shape, never its step or image GUIDs`n(PF-REG-003)."

function Convert-Source($map, [string]$sourcePath, [string]$targetPath) {
    $text = Read-Source $sourcePath
    if (-not $sourcePath.EndsWith('.md')) {
        return "$header`n`n# $(Split-Path -Leaf $sourcePath)`n`n$codeIntro`n`n``````csharp`n$($text.TrimEnd())`n```````n"
    }

    $text = [regex]::Replace($text, '(?s)<!-- pillaro:framework-only -->.*?<!-- /pillaro:framework-only -->\n?', '')

    if ($sourcePath -eq 'ai/project-setup.md') {
        # In a solution this file names its projects. The plugin cannot know them, so it says how to find them.
        $intro = @'
# Project setup

How to find the projects, paths and reference files the skills name. If the solution has
`.pillaro/project-setup.md`, take the values from there: its team maintains it.

## Input values

| Value | How to find it |
|---|---|
| `LogicProject` | the folder of the project with the task classes (`TaskBase<...>`) and the plugin classes; the template names it `<Solution>.Logic` or `Logic` |
| `TestsProject` | the folder of the project that references `Pillaro.Dataverse.PluginFramework.Testing` |

'@.Replace("`r`n", "`n")
        $start = $text.IndexOf("## Derived paths`n")
        $end = $text.IndexOf("## This solution`n")
        if ($start -lt 0 -or $end -lt 0) { throw "ai/project-setup.md no longer has the sections this script expects." }
        $text = $intro + "`n" + $text.Substring($start, $end - $start).TrimEnd() + "`n"
        $text = $text.Replace('Until this solution has its own tasks, they are
copies from the framework''s examples; replace the links with your own files once you have them.'.Replace("`r`n", "`n"),
            "Tasks and tests the solution already has are the better`nreference, if it has any; these are copies from the framework's examples.")
    }

    # In the plugin the rules are not in AGENTS.md. A line that also names CLAUDE.md is about the solution's own files.
    $text = (($text -split "`n") | ForEach-Object {
            if ($_ -match 'CLAUDE\.md|\]\([^)]*AGENTS\.md') { $_ } else { $_.Replace('AGENTS.md', 'framework-rules.md') }
        }) -join "`n"

    if ($sourcePath -eq 'ai/entry/AGENTS.md') {
        $split = $text.IndexOf("`n") + 1
        if (-not $text.StartsWith('# ')) { throw 'ai/entry/AGENTS.md no longer starts with a title.' }
        $note = @'

> This copy belongs to the plugin. Where the solution has its own `AGENTS.md`, that one wins: it matches the
> framework version used there and holds the team's own rules.
'@.Replace("`r`n", "`n") + "`n"
        $text = $text.Substring(0, $split) + $note + $text.Substring($split)
    }

    $evaluator = {
        param($match)
        Convert-Link $map $sourcePath $targetPath $match.Groups[1].Value $match.Groups[2].Value
    }
    $text = [regex]::Replace($text, '\[([^\]\n]*(?:\n[^\]\n]+)?)\]\(([^)\s]+)\)', $evaluator)

    $text = $text.Replace('`docs/ai/rules/', '`references/rules/').Replace('`docs/ai/analysis-workflow.md`', '`references/analysis-workflow.md`')
    $text = $text.Replace('`docs/ai/verify.md`', '`references/verify.md`').Replace('`.github/project-setup.md`', '`references/project-setup.md`')

    # Front matter has to stay first. Only a skill needs it: the one of the instructions tells Copilot which files they
    # apply to, and the directory refuses its path patterns.
    if ($text.StartsWith("---`n")) {
        $end = $text.IndexOf("`n---`n", 4)
        if (-not $sourcePath.EndsWith('/SKILL.md')) { return "$header`n`n" + $text.Substring($end + 5).TrimStart("`n") }
        return $text.Substring(0, $end) + "`n$allowedTools`n---`n`n$header`n" + $text.Substring($end + 5)
    }
    return "$header`n`n$text"
}

$output = [ordered]@{}
foreach ($skill in $skills.Keys) {
    $map = $skills[$skill]
    foreach ($source in $map.Keys) { $output["skills/$skill/$($map[$source])"] = Convert-Source $map $source $map[$source] }
}

$manifest = Read-Source 'plugin/.claude-plugin/plugin.json' | ConvertFrom-Json
$schema = 'https://agent-plugins.org/schemas/1.0.0/plugin.schema.json'
$keywords = ($manifest.keywords | ForEach-Object { '"{0}"' -f $_ }) -join ', '
$lines = @('  "$schema": "{0}"' -f $schema)
foreach ($name in 'name', 'version', 'description', 'homepage', 'repository', 'license') {
    $lines += '  "{0}": "{1}"' -f $name, $manifest.$name
}
$lines += '  "author": {{ "name": "{0}" }}' -f $manifest.author.name
$lines += '  "keywords": [{0}]' -f $keywords
$output['plugin.json'] = "{`n" + ($lines -join ",`n") + "`n}`n"

$changed = @()
foreach ($path in $output.Keys) {
    $file = Join-Path $plugin $path
    if ((Test-Path -LiteralPath $file) -and (Read-Source "plugin/$path") -ceq $output[$path]) { continue }
    $changed += "write   plugin/$path"
    if (-not $Check) {
        New-Item -ItemType Directory -Force (Split-Path -Parent $file) | Out-Null
        [System.IO.File]::WriteAllText($file, $output[$path], $utf8)
    }
}

# A skill's references/ holds nothing but generated files, so one that is no longer written is left over.
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $plugin 'skills') -Recurse -File) {
    $path = $file.FullName.Substring($plugin.Length + 1).Replace('\', '/')
    if ($output.Contains($path) -or $path -notmatch '^skills/[^/]+/references/') { continue }
    $changed += "remove  plugin/$path"
    if (-not $Check) { Remove-Item -LiteralPath $file.FullName }
}

$changed | ForEach-Object { Write-Host "  $_" }

# What Claude's plugin directory refuses and 'claude plugin validate' does not report.
$refused = @()
foreach ($file in Get-ChildItem -LiteralPath $plugin -Recurse -File -Force) {
    $path = $file.FullName.Substring($plugin.Length + 1).Replace('\', '/')
    if ($file.Extension -notin '.md', '.json', '.png') { $refused += "$path - only Markdown, JSON and PNG files" }
    if ($file.Name -in 'AGENTS.md', 'CLAUDE.md', 'CLAUDE.local.md') { $refused += "$path - file name reserved for a project" }
    if ($file.Extension -ne '.md') { continue }
    $text = Read-Source "plugin/$path"
    if (-not $text.StartsWith("---`n")) { continue }
    $front = $text.Substring(0, $text.IndexOf("`n---`n", 4))
    if ($front -match '(?m)^allowed-tools:(?!\s*Read\s*$)') { $refused += "$path - allowed-tools may only be Read" }
    if ($front.Contains('*')) { $refused += "$path - path pattern in the front matter" }
}
if ($refused.Count -gt 0) { throw "The plugin directory would refuse:`n  $($refused -join "`n  ")" }

if ($Check -and $changed.Count -gt 0) {
    Write-Error 'The agent plugin is out of date. Run scripts/Update-AgentPlugin.ps1 and commit the result.'
}
Write-Host "Agent plugin: $($output.Count) generated files, $($changed.Count) changed."
