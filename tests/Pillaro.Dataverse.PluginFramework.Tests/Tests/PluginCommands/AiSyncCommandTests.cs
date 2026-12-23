using System.Text.RegularExpressions;
using Pillaro.Dataverse.PluginFramework.Cli.AiInstructions;
using Pillaro.Dataverse.PluginFramework.Cli.PluginCommands;

namespace Pillaro.Dataverse.PluginFramework.Tests.Tests.PluginCommands;

public class AiSyncCommandTests
{
    [Theory]
    // A rule linking to a sibling rule and to the verify page, both shipped
    [InlineData("docs/ai/rules/20-task.md", ".pillaro/ai/rules/20-task.md", "./30-validation.md", "30-validation.md")]
    [InlineData("docs/ai/rules/20-task.md", ".pillaro/ai/rules/20-task.md", "../verify.md#fast-loop", "../verify.md#fast-loop")]
    // A rule linking to framework docs that are not shipped: the release on GitHub
    [InlineData("docs/ai/rules/20-task.md", ".pillaro/ai/rules/20-task.md", "../../plugins/task-model.md",
        "https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/1.3.0/docs/plugins/task-model.md")]
    // A skill linking to a Copilot instruction file, which is shipped with a prefix
    [InlineData("ai/skills/dataverse-plugin-build/SKILL.md", ".claude/skills/dataverse-plugin-build/SKILL.md", "../../../.github/instructions/tests.instructions.md",
        "../../../.github/instructions/dataverse-plugin-tests.instructions.md")]
    // The framework's project-setup.md stands for the solution's own
    [InlineData(".github/instructions/tasks.instructions.md", ".github/instructions/dataverse-plugin-tasks.instructions.md", "../project-setup.md",
        "../../.pillaro/project-setup.md")]
    // Entry files land in the solution root
    [InlineData("ai/entry/copilot-instructions.md", ".github/copilot-instructions.md", "./AGENTS.md", "../AGENTS.md")]
    [InlineData("ai/entry/AGENTS.md", "AGENTS.md", "../../docs/ai/rules/", ".pillaro/ai/rules/")]
    [InlineData("docs/ai/rules/20-task.md", ".pillaro/ai/rules/20-task.md", "https://example.com/x", "https://example.com/x")]
    // An absolute link to the framework's main branch follows the release like a relative one
    [InlineData("docs/ai/rules/20-task.md", ".pillaro/ai/rules/20-task.md",
        "https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/task-model.md#x",
        "https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/1.3.0/docs/plugins/task-model.md#x")]
    [InlineData("docs/ai/rules/20-task.md", ".pillaro/ai/rules/20-task.md", "#naming", "#naming")]
    public void RewriteLink_PointsAtTheShippedCopyOrAtTheRelease(string sourcePath, string targetPath, string url, string expected)
    {
        var rewritten = AiInstructionRenderer.RewriteLink(sourcePath, targetPath, url, "1.3.0");

        Assert.Equal(expected, rewritten);
    }

    [Theory]
    [InlineData("1.3.0", "1.3.0")]
    [InlineData("1.3.0-rc.1", "main")]
    [InlineData("1.0.0", "main")]
    public void GitRefFor_UsesTheReleaseTagOnlyForARelease(string version, string expected)
    {
        Assert.Equal(expected, AiInstructionRenderer.GitRefFor(version));
    }

    [Fact]
    public async Task AiSync_IntoAnEmptySolution_WritesInstructionsWhoseLinksAllResolve()
    {
        using var root = new TempRoot();

        var exitCode = await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);

        Assert.Equal(0, exitCode);
        foreach (var expected in new[]
                 {
                     "AGENTS.md", "CLAUDE.md", ".github/copilot-instructions.md", ".pillaro/project-setup.md",
                     ".pillaro/ai/rules/20-task.md", ".pillaro/ai/verify.md", ".github/instructions/dataverse-plugin-tasks.instructions.md",
                     ".claude/skills/dataverse-plugin-plan/SKILL.md", ".agents/skills/dataverse-plugin-plan/SKILL.md",
                     ".pillaro/ai/examples/ValidateNames.cs.txt", AiInstructionLayout.ManifestPath
                 })
        {
            Assert.True(File.Exists(root.File(expected)), $"Missing {expected}");
        }

        var broken = BrokenRelativeLinks(root.Path);
        Assert.True(broken.Count == 0, "Broken links: " + string.Join(", ", broken));
    }

    [Fact]
    public async Task AiSync_ManagedFiles_HaveTheHeaderAndNoFrameworkOnlySections()
    {
        using var root = new TempRoot();

        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);

        var verify = File.ReadAllText(root.File(".pillaro/ai/verify.md"));
        Assert.StartsWith(AiInstructionRenderer.ManagedHeader, verify, StringComparison.Ordinal);
        Assert.DoesNotContain("Dataverse Plugin Framework.sln", verify, StringComparison.Ordinal);
        Assert.DoesNotContain("pillaro:framework-only", verify, StringComparison.Ordinal);

        // The front matter stays first, the header follows it.
        var skill = File.ReadAllText(root.File(".claude/skills/dataverse-plugin-plan/SKILL.md"));
        Assert.StartsWith("---\nname: dataverse-plugin-plan\n", skill, StringComparison.Ordinal);
        Assert.Contains(AiInstructionRenderer.ManagedHeader, skill, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AiSync_Again_KeepsTheTeamsContentOutsideTheBlockAndRestoresTheBlock()
    {
        using var root = new TempRoot();
        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);

        var agents = root.File("AGENTS.md");
        var original = File.ReadAllText(agents);
        var edited = original
            .Replace("Hard boundaries — read first", "Edited inside the block", StringComparison.Ordinal)
            + "\n- Our own rule: invoices are never deleted.\n";
        File.WriteAllText(agents, edited);

        var exitCode = await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);

        var synced = File.ReadAllText(agents);
        Assert.Equal(0, exitCode);
        Assert.Contains("Hard boundaries — read first", synced, StringComparison.Ordinal);
        Assert.DoesNotContain("Edited inside the block", synced, StringComparison.Ordinal);
        Assert.Contains("Our own rule: invoices are never deleted.", synced, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AiSync_ExistingFileWithoutTheBlock_PutsTheBlockFirstAndKeepsTheFile()
    {
        using var root = new TempRoot();
        File.WriteAllText(root.File("CLAUDE.md"), "Always answer in Czech.\n");

        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);

        var claude = File.ReadAllText(root.File("CLAUDE.md"));
        Assert.StartsWith(AiInstructionSync.BlockBegin, claude, StringComparison.Ordinal);
        Assert.Contains("@AGENTS.md", claude, StringComparison.Ordinal);
        Assert.EndsWith("Always answer in Czech.\n", claude, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AiSync_ProjectSetup_IsFilledFromTheProjectsOnceAndNeverOverwritten()
    {
        using var root = new TempRoot();
        root.WriteProject("src/Contoso.Logic/Contoso.Logic.csproj", """<PackageReference Include="Pillaro.Dataverse.PluginFramework" Version="1.3.0" />""");
        root.WriteProject("src/Contoso.Tests/Contoso.Tests.csproj", """<PackageReference Include="Pillaro.Dataverse.PluginFramework.Testing" Version="1.3.0" />""");

        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);

        var setupPath = root.File(AiInstructionLayout.ProjectSetupPath);
        var setup = File.ReadAllText(setupPath);
        Assert.Contains("`src/Contoso.Logic`", setup, StringComparison.Ordinal);
        Assert.Contains("`src/Contoso.Tests`", setup, StringComparison.Ordinal);

        File.WriteAllText(setupPath, "our own setup\n");
        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);

        Assert.Equal("our own setup\n", File.ReadAllText(setupPath));
    }

    [Fact]
    public async Task AiSync_ManagedFileNoLongerShipped_IsRemoved()
    {
        using var root = new TempRoot();
        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);

        // A file an older version shipped: listed in the manifest, not shipped any more.
        var stale = root.File(".pillaro/ai/rules/99-retired.md");
        File.WriteAllText(stale, "old rule\n");
        var manifestPath = root.File(AiInstructionLayout.ManifestPath);
        File.WriteAllText(manifestPath, File.ReadAllText(manifestPath).Replace("\"Files\": [", "\"Files\": [\n    \".pillaro/ai/rules/99-retired.md\",", StringComparison.Ordinal));

        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);

        Assert.False(File.Exists(stale));
    }

    [Theory]
    // The team's own file, inside the solution
    [InlineData("Logic/Tasks/Contact/Keep.cs")]
    [InlineData(".github/instructions/team.instructions.md")]
    [InlineData(".pillaro/project-setup.md")]
    // Outside the solution
    [InlineData("../outside-ai-sync.txt")]
    [InlineData(".pillaro/ai/../../../outside-ai-sync.txt")]
    [InlineData("ABSOLUTE")]
    public async Task AiSync_ManifestListingAFileOutsideTheManagedArea_NeverRemovesIt(string listed)
    {
        using var parent = new TempRoot();
        var rootPath = parent.File("solution");
        Directory.CreateDirectory(rootPath);
        await PluginCommandRouter.RunAsync(["ai-sync", "--root", rootPath]);

        var victim = listed switch
        {
            "ABSOLUTE" => parent.File("outside-ai-sync.txt"),
            _ when listed.Contains("..", StringComparison.Ordinal) => parent.File("outside-ai-sync.txt"),
            _ => Path.Combine(rootPath, listed.Replace('/', Path.DirectorySeparatorChar))
        };
        var entry = listed == "ABSOLUTE" ? victim.Replace("\\", "\\\\", StringComparison.Ordinal) : listed;
        Directory.CreateDirectory(Path.GetDirectoryName(victim)!);
        File.WriteAllText(victim, "not yours\n");
        var manifestPath = Path.Combine(rootPath, ".pillaro", "ai", "manifest.json");
        File.WriteAllText(manifestPath, File.ReadAllText(manifestPath).Replace("\"Files\": [", $"\"Files\": [\n    \"{entry}\",", StringComparison.Ordinal));

        Assert.Equal(3, await PluginCommandRouter.RunAsync(["ai-sync", "--root", rootPath, "--check"]));
        Assert.Equal(0, await PluginCommandRouter.RunAsync(["ai-sync", "--root", rootPath]));

        Assert.True(File.Exists(victim), $"ai-sync removed {victim}");
        Assert.DoesNotContain(listed == "ABSOLUTE" ? "outside-ai-sync" : listed, File.ReadAllText(manifestPath), StringComparison.Ordinal);
        Assert.Equal(0, await PluginCommandRouter.RunAsync(["ai-sync", "--root", rootPath, "--check"]));
    }

    [Fact]
    public async Task AiSync_ManagedFolderIsALinkOutOfTheSolution_RefusesAndWritesNothingThere()
    {
        using var parent = new TempRoot();
        var rootPath = parent.File("solution");
        var outside = parent.File("outside");
        Directory.CreateDirectory(rootPath);
        Directory.CreateDirectory(outside);
        var link = Path.Combine(rootPath, ".pillaro");
        try
        {
            Directory.CreateSymbolicLink(link, outside);
        }
        catch (Exception ex) when ((ex is IOException or UnauthorizedAccessException) && OperatingSystem.IsWindows())
        {
            // Windows without Developer Mode cannot create a symbolic link, but any user can create a
            // junction, which a sync must refuse just the same.
            using var mklink = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{outside}\"")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            })!;
            mklink.WaitForExit();
            Assert.True(Directory.Exists(link), "the junction could not be created");
        }

        try
        {
            var exitCode = await PluginCommandRouter.RunAsync(["ai-sync", "--root", rootPath]);

            Assert.Equal(1, exitCode);
            var written = Directory.EnumerateFileSystemEntries(outside, "*", SearchOption.AllDirectories).ToList();
            Assert.True(written.Count == 0, "written outside the solution: " + string.Join(", ", written));
            Assert.False(File.Exists(Path.Combine(rootPath, "AGENTS.md")), "nothing may be written before the refusal");
        }
        finally
        {
            // Remove the link itself; a recursive delete of the parent cannot remove a junction.
            Directory.Delete(link);
        }
    }

    [Fact]
    public async Task AiSync_OverThePillaroNamesOfAnEarlierRelease_ReplacesThem()
    {
        using var root = new TempRoot();
        Assert.Equal(0, await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]));
        string[] old = [".claude/skills/pillaro-tests/SKILL.md", ".agents/skills/pillaro-tests/SKILL.md", ".github/instructions/pillaro-tasks.instructions.md"];
        foreach (var path in old)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(root.File(path))!);
            File.WriteAllText(root.File(path), "from 1.3.0-rc.4");
        }
        var manifestPath = root.File(AiInstructionLayout.ManifestPath);
        var anchor = "    \".claude/skills/dataverse-plugin-plan/SKILL.md\",";
        var manifest = File.ReadAllText(manifestPath);
        Assert.Contains(anchor, manifest);
        File.WriteAllText(manifestPath, manifest.Replace(anchor, anchor + string.Concat(old.Select(path => $"\n    \"{path}\",")), StringComparison.Ordinal));

        Assert.Equal(0, await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]));

        Assert.All(old, path => Assert.False(File.Exists(root.File(path)), path));
        Assert.True(File.Exists(root.File(".claude/skills/dataverse-plugin-build/SKILL.md")));
        Assert.Equal(0, await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path, "--check"]));
    }

    [Fact]
    public void IsManagedPath_AcceptsOnlyRelativePathsInsideTheManagedFolders()
    {
        Assert.True(AiInstructionLayout.IsManagedPath(".pillaro/ai/rules/99-retired.md"));
        Assert.True(AiInstructionLayout.IsManagedPath(".github/instructions/dataverse-plugin-old.instructions.md"));
        Assert.True(AiInstructionLayout.IsManagedPath(".claude/skills/dataverse-plugin-plan/SKILL.md"));
        Assert.True(AiInstructionLayout.IsManagedPath(".agents/skills/dataverse-plugin-build/SKILL.md"));
        // Names used up to 1.3.0-rc.4
        Assert.True(AiInstructionLayout.IsManagedPath(".github/instructions/pillaro-old.instructions.md"));
        Assert.True(AiInstructionLayout.IsManagedPath(".claude/skills/pillaro-old/SKILL.md"));
        Assert.True(AiInstructionLayout.IsManagedPath(".agents/skills/pillaro-old/SKILL.md"));

        // The name is generic enough for a team to use it for a skill of its own.
        Assert.False(AiInstructionLayout.IsManagedPath(".claude/skills/dataverse-plugin-review/SKILL.md"));
        Assert.False(AiInstructionLayout.IsManagedPath(AiInstructionLayout.ManifestPath));
        Assert.False(AiInstructionLayout.IsManagedPath(".pillaro/ai/"));
        Assert.False(AiInstructionLayout.IsManagedPath(".pillaro/ai/../../x"));
        Assert.False(AiInstructionLayout.IsManagedPath(".pillaro/ai/./x"));
        Assert.False(AiInstructionLayout.IsManagedPath(".pillaro/ai//x"));
        Assert.False(AiInstructionLayout.IsManagedPath(".pillaro\\ai\\x"));
        Assert.False(AiInstructionLayout.IsManagedPath("/etc/passwd"));
        Assert.False(AiInstructionLayout.IsManagedPath("C:/Windows/win.ini"));
        Assert.False(AiInstructionLayout.IsManagedPath("AGENTS.md"));
        Assert.False(AiInstructionLayout.IsManagedPath(""));
    }

    [Theory]
    // A sentence that mentions the marker
    [InlineData("The framework block starts at the `<!-- pillaro:begin` comment below.\n")]
    // An inline example of both markers
    [InlineData("Never edit inside `<!-- pillaro:begin -->` … `<!-- pillaro:end -->`.\n")]
    // A fenced example of both markers
    [InlineData("```md\n<!-- pillaro:begin — example -->\nexample\n<!-- pillaro:end -->\n```\n")]
    public async Task AiSync_TeamTextMentioningTheMarkers_IsKept(string mention)
    {
        using var root = new TempRoot();
        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);
        var agents = root.File("AGENTS.md");
        var team = "# Our solution\n\n" + mention + "TEAM RULE A\n\n";
        File.WriteAllText(agents, team + File.ReadAllText(agents) + "\nTEAM RULE B\n");

        Assert.Equal(0, await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]));

        var text = File.ReadAllText(agents);
        Assert.StartsWith(team, text, StringComparison.Ordinal);
        Assert.EndsWith("\nTEAM RULE B\n", text, StringComparison.Ordinal);
        Assert.Equal(1, Regex.Matches(text, "^<!-- pillaro:end -->$", RegexOptions.Multiline).Count - (mention.Contains("```", StringComparison.Ordinal) ? 1 : 0));
    }

    [Theory]
    [InlineData("<!-- pillaro:begin -->\nold\n")]
    [InlineData("<!-- pillaro:begin -->\na\n<!-- pillaro:end -->\n<!-- pillaro:begin -->\nb\n<!-- pillaro:end -->\n")]
    [InlineData("<!-- pillaro:end -->\n<!-- pillaro:begin -->\n")]
    public async Task AiSync_MalformedBlock_RefusesAndChangesNothing(string content)
    {
        using var root = new TempRoot();
        var agents = root.File("AGENTS.md");
        File.WriteAllText(agents, "# Ours\n" + content);

        var exitCode = await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);

        Assert.Equal(1, exitCode);
        Assert.Equal("# Ours\n" + content, File.ReadAllText(agents));
        Assert.False(File.Exists(root.File("CLAUDE.md")), "nothing may be written before the refusal");
    }

    [Fact]
    public async Task AiSync_TeamFileNotInUtf8_RefusesAndChangesNothing()
    {
        using var root = new TempRoot();
        var claude = root.File("CLAUDE.md");
        // "Pravidla týmu: žádné změny" in Windows-1250
        var bytes = new byte[] { 0x50, 0x72, 0x61, 0x76, 0x69, 0x64, 0x6C, 0x61, 0x20, 0x74, 0xFD, 0x6D, 0x75, 0x3A, 0x20, 0x9E, 0xE1, 0x64, 0x6E, 0xE9, 0x0A };
        File.WriteAllBytes(claude, bytes);

        var exitCode = await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);

        Assert.Equal(1, exitCode);
        Assert.Equal(bytes, File.ReadAllBytes(claude));
        Assert.False(File.Exists(root.File("AGENTS.md")), "nothing may be written before the refusal");
    }

    [Fact]
    public async Task AiSync_TeamFileWithBomAndCrlf_KeepsBothAndTheTeamsBytes()
    {
        using var root = new TempRoot();
        var agents = root.File("AGENTS.md");
        var team = "# Naše řešení\r\n\r\nPravidlo týmu.\r\n";
        File.WriteAllBytes(agents, [0xEF, 0xBB, 0xBF, .. System.Text.Encoding.UTF8.GetBytes(team)]);

        Assert.Equal(0, await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]));

        var bytes = File.ReadAllBytes(agents);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
        var text = System.Text.Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.DoesNotContain(Regex.Replace(text, "\r\n", string.Empty), "\n", StringComparison.Ordinal);
        Assert.EndsWith(team, text, StringComparison.Ordinal);
        Assert.Equal(0, await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path, "--check"]));
    }

    [Fact]
    public async Task AiSync_ManifestEntryDifferingOnlyInCase_NeverRemovesTheShippedFile()
    {
        using var root = new TempRoot();
        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);
        var manifestPath = root.File(AiInstructionLayout.ManifestPath);
        File.WriteAllText(manifestPath, File.ReadAllText(manifestPath).Replace("\".pillaro/ai/verify.md\"", "\".pillaro/ai/Verify.md\"", StringComparison.Ordinal));

        Assert.Equal(0, await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]));

        Assert.True(File.Exists(root.File(".pillaro/ai/verify.md")));
        Assert.Equal(0, await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path, "--check"]));
    }

    [Theory]
    [InlineData("-check")]
    [InlineData("check")]
    public async Task AiSync_SingleDashOrBareWord_ReturnsExitCode2(string option)
    {
        using var root = new TempRoot();

        Assert.Equal(2, await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path, option]));
        Assert.Empty(Directory.EnumerateFileSystemEntries(root.Path));
    }

    [Fact]
    public async Task AiSync_Check_ReturnsExitCode3WhenOutOfDateAnd0AfterASync()
    {
        using var root = new TempRoot();

        var before = await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path, "--check"]);
        Assert.Equal(3, before);
        Assert.False(File.Exists(root.File("AGENTS.md")), "--check must not write anything");

        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);
        var after = await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path, "--check"]);

        Assert.Equal(0, after);
    }

    [Theory]
    [InlineData("--frobnicate")]
    [InlineData("--root")]
    public async Task AiSync_InvalidOptions_ReturnExitCode2(string option)
    {
        var args = option == "--root"
            ? new[] { "ai-sync", "--root", Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()) }
            : ["ai-sync", option];

        var exitCode = await PluginCommandRouter.RunAsync(args);

        Assert.Equal(2, exitCode);
    }

    [Theory]
    // A value after --check would otherwise make it a value option, and the run a full sync
    [InlineData("--check", "true")]
    // A path option without its folder must not fall back to discovery
    [InlineData("--root", null)]
    [InlineData("--logic-project", null)]
    [InlineData("--tests-project", null)]
    public async Task AiSync_MalformedOption_ReturnsExitCode2AndWritesNothing(string option, string? value)
    {
        using var root = new TempRoot();
        var args = new List<string> { "ai-sync" };
        if (option != "--root")
        {
            args.AddRange(["--root", root.Path]);
        }

        args.Add(option);
        if (value is not null)
        {
            args.Add(value);
        }

        var exitCode = await PluginCommandRouter.RunAsync([.. args]);

        Assert.Equal(2, exitCode);
        Assert.Empty(Directory.EnumerateFileSystemEntries(root.Path));
    }

    [Fact]
    public async Task AiSync_MissingManifest_IsOutOfDateAndCheckWritesNothing()
    {
        using var root = new TempRoot();
        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);
        File.Delete(root.File(AiInstructionLayout.ManifestPath));

        var check = await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path, "--check"]);

        Assert.Equal(3, check);
        Assert.False(File.Exists(root.File(AiInstructionLayout.ManifestPath)), "--check must not write the manifest");

        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);
        Assert.Equal(0, await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path, "--check"]));
    }

    [Fact]
    public async Task AiSync_IncompleteManifest_IsOutOfDate()
    {
        using var root = new TempRoot();
        await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path]);
        var manifestPath = root.File(AiInstructionLayout.ManifestPath);
        var manifest = File.ReadAllText(manifestPath);
        File.WriteAllText(manifestPath, manifest.Replace("    \".claude/skills/dataverse-plugin-plan/SKILL.md\",\n", string.Empty, StringComparison.Ordinal)
            .Replace("    \".claude/skills/dataverse-plugin-plan/SKILL.md\",\r\n", string.Empty, StringComparison.Ordinal));
        var incomplete = File.ReadAllText(manifestPath);
        Assert.NotEqual(manifest, incomplete);

        var check = await PluginCommandRouter.RunAsync(["ai-sync", "--root", root.Path, "--check"]);

        Assert.Equal(3, check);
        Assert.Equal(incomplete, File.ReadAllText(manifestPath));
    }

    [Fact]
    public async Task FindRoot_SiblingSolutionsInOneRepository_SelectsTheNearestSolution()
    {
        using var repository = new TempRoot();
        Directory.CreateDirectory(repository.File(".git"));
        foreach (var name in new[] { "Alpha", "Beta" })
        {
            Directory.CreateDirectory(repository.File(name));
            File.WriteAllText(repository.File($"{name}/{name}.slnx"), "<Solution />");
            repository.WriteProject($"{name}/Logic/{name}.Logic.csproj", """<PackageReference Include="Pillaro.Dataverse.PluginFramework" Version="1.3.0" />""");
            repository.WriteProject($"{name}/Tests/{name}.Tests.csproj", """<PackageReference Include="Pillaro.Dataverse.PluginFramework.Testing" Version="1.3.0" />""");
            Directory.CreateDirectory(repository.File($"{name}/Logic/Tools/AI"));
        }

        foreach (var name in new[] { "Alpha", "Beta" })
        {
            var root = AiInstructionSync.FindRoot(repository.File($"{name}/Logic/Tools/AI"));
            Assert.Equal(repository.File(name), root);

            await PluginCommandRouter.RunAsync(["ai-sync", "--root", root]);
            var setup = File.ReadAllText(Path.Combine(root, ".pillaro", "project-setup.md"));
            Assert.Contains("`Logic`", setup, StringComparison.Ordinal);
            Assert.Contains("`Tests`", setup, StringComparison.Ordinal);
        }

        Assert.False(File.Exists(repository.File("AGENTS.md")), "the repository root must stay untouched");
    }

    [Fact]
    public void FindRoot_WithoutSolution_UsesTheNearestGitRoot()
    {
        using var repository = new TempRoot();
        Directory.CreateDirectory(repository.File(".git"));
        Directory.CreateDirectory(repository.File("src/Logic"));

        Assert.Equal(repository.Path, AiInstructionSync.FindRoot(repository.File("src/Logic")));
    }

    private static List<string> BrokenRelativeLinks(string root)
    {
        var broken = new List<string>();
        var link = new Regex(@"\]\((?<url>[^)\s]+)\)", RegexOptions.CultureInvariant);

        foreach (var file in Directory.EnumerateFiles(root, "*.md", SearchOption.AllDirectories))
        {
            foreach (Match match in link.Matches(File.ReadAllText(file)))
            {
                var url = match.Groups["url"].Value;
                if (url.StartsWith('#') || url.Contains(':', StringComparison.Ordinal))
                {
                    continue;
                }

                var path = url.Split('#')[0];
                var target = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, path));
                if (!File.Exists(target) && !Directory.Exists(target))
                {
                    broken.Add($"{Path.GetRelativePath(root, file)} -> {url}");
                }
            }
        }

        return broken;
    }

    private sealed class TempRoot : IDisposable
    {
        public TempRoot()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ai-sync-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public string File(string relativePath)
        {
            return System.IO.Path.Combine(Path, relativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
        }

        public void WriteProject(string relativePath, string itemGroupContent)
        {
            var file = File(relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
            System.IO.File.WriteAllText(file, $"<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup>{itemGroupContent}</ItemGroup></Project>");
        }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }
}
