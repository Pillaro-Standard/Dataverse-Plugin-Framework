using System.Text.Json;

namespace Pillaro.Dataverse.PluginFramework.Cli.AiInstructions;

internal enum AiSyncAction
{
    Created,
    Updated,
    Unchanged,
    Removed,

    /// <summary>A manifest entry outside the managed area: never removed, dropped from the manifest.</summary>
    Ignored
}

internal sealed record AiSyncChange(string Path, AiSyncAction Action);

internal sealed record AiSyncOptions(
    string RootDirectory,
    string Version,
    bool CheckOnly,
    string? LogicProject = null,
    string? TestsProject = null);

/// <summary>
/// Writes the AI instructions into a consuming solution: managed files are overwritten, the marked
/// block in AGENTS.md, CLAUDE.md and copilot-instructions.md is replaced and the rest of those files
/// kept, project-setup.md is created only once, and managed files a newer version no longer ships
/// are removed (tracked in <see cref="AiInstructionLayout.ManifestPath"/>).
/// </summary>
internal static class AiInstructionSync
{
    public const string BlockBegin =
        "<!-- pillaro:begin — managed by pillaro-dv ai-sync: this block is replaced on every sync; write your own content outside it -->";

    public const string BlockEnd = "<!-- pillaro:end -->";

    private const string BlockBeginPrefix = "<!-- pillaro:begin";

    private static readonly Dictionary<string, string> BlockSeedTails = new(StringComparer.Ordinal)
    {
        ["AGENTS.md"] = "\n## Rules of this solution\n\nYour team's own rules go here, outside the managed block — `ai-sync` keeps them.\n"
    };

    private static readonly JsonSerializerOptions ManifestJson = new() { WriteIndented = true };

    public static IReadOnlyList<AiSyncChange> Run(IReadOnlyDictionary<string, string> sources, AiSyncOptions options)
    {
        // Plan first, write last: every path is checked and every team file read and parsed before the
        // first write, so a refusal or a malformed file leaves the solution exactly as it was.
        var gitRef = AiInstructionRenderer.GitRefFor(options.Version);
        var changes = new List<AiSyncChange>();
        var writes = new List<PlannedWrite>();
        var deletes = new List<string>();
        var managed = new SortedDictionary<string, string>(StringComparer.Ordinal);

        foreach (var (sourcePath, content) in sources)
        {
            foreach (var target in AiInstructionLayout.TargetsFor(sourcePath))
            {
                var rendered = AiInstructionRenderer.Render(sourcePath, content, target, gitRef);
                var fullPath = FullPath(options.RootDirectory, target.Path);

                switch (target.Kind)
                {
                    case AiTargetKind.Managed:
                        managed[target.Path] = rendered;
                        break;

                    case AiTargetKind.Block:
                        var team = AiText.ReadTeamFile(fullPath, target.Path);
                        BlockSeedTails.TryGetValue(target.Path, out var seedTail);
                        string updated;
                        try
                        {
                            updated = ApplyBlock(team?.Text, rendered, seedTail);
                        }
                        catch (FormatException ex)
                        {
                            throw new InvalidOperationException($"{target.Path}: {ex.Message} Fix the file by hand and run ai-sync again; nothing was changed.", ex);
                        }

                        Plan(changes, writes, new(target.Path, fullPath, updated, team?.Format), team?.Text);
                        break;

                    case AiTargetKind.Seed:
                        if (File.Exists(fullPath))
                        {
                            changes.Add(new(target.Path, AiSyncAction.Unchanged));
                            break;
                        }

                        Plan(changes, writes, new(target.Path, fullPath, FillProjectSetup(rendered, options), null), null);
                        break;
                }
            }
        }

        foreach (var (path, content) in managed)
        {
            var fullPath = FullPath(options.RootDirectory, path);
            Plan(changes, writes, new(path, fullPath, content, null), AiText.ReadOrNull(fullPath));
        }

        // Case-insensitive: on Windows and macOS a file renamed only in letter case is the same file,
        // and removing the old name would remove the file just written.
        foreach (var stale in ReadManifest(options.RootDirectory).Except(managed.Keys, StringComparer.OrdinalIgnoreCase).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!AiInstructionLayout.IsManagedPath(stale))
            {
                // Never a file outside the managed area, whatever the manifest lists. The rewritten
                // manifest drops the entry, so --check reports it until the next sync.
                changes.Add(new(stale, AiSyncAction.Ignored));
                continue;
            }

            var fullPath = FullPath(options.RootDirectory, stale);
            if (File.Exists(fullPath))
            {
                changes.Add(new(stale, AiSyncAction.Removed));
                deletes.Add(fullPath);
            }
        }

        // The manifest is part of the result: without it the next sync cannot remove files a newer
        // version stops shipping, so a missing or outdated manifest makes --check fail as well.
        var manifestPath = FullPath(options.RootDirectory, AiInstructionLayout.ManifestPath);
        Plan(changes, writes, new(AiInstructionLayout.ManifestPath, manifestPath, ManifestText(managed.Keys), null), AiText.ReadOrNull(manifestPath));

        if (!options.CheckOnly)
        {
            foreach (var write in writes)
            {
                AiText.Write(write.FullPath, write.Content, write.Format);
            }

            foreach (var path in deletes)
            {
                File.Delete(path);
            }
        }

        return changes.OrderBy(change => change.Path, StringComparer.Ordinal).ToList();
    }

    private sealed record PlannedWrite(string Path, string FullPath, string Content, AiTextFormat? Format);

    private static void Plan(List<AiSyncChange> changes, List<PlannedWrite> writes, PlannedWrite write, string? existing)
    {
        if (existing is not null && string.Equals(existing, write.Content, StringComparison.Ordinal))
        {
            changes.Add(new(write.Path, AiSyncAction.Unchanged));
            return;
        }

        changes.Add(new(write.Path, existing is null ? AiSyncAction.Created : AiSyncAction.Updated));
        writes.Add(write);
    }

    /// <summary>
    /// The solution root: the nearest folder, starting at <paramref name="startDirectory"/> and going up,
    /// that holds .git, a .sln or a .slnx file; the start folder when there is none. Nearest wins, so a
    /// solution inside a larger repository is synced on its own.
    /// </summary>
    public static string FindRoot(string startDirectory)
    {
        for (var directory = new DirectoryInfo(Path.GetFullPath(startDirectory)); directory is not null; directory = directory.Parent)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, ".git"))
                || File.Exists(Path.Combine(directory.FullName, ".git"))
                || directory.EnumerateFiles("*.sln").Any()
                || directory.EnumerateFiles("*.slnx").Any())
            {
                return directory.FullName;
            }
        }

        return Path.GetFullPath(startDirectory);
    }

    internal static string ApplyBlock(string? existing, string blockContent, string? seedTail)
    {
        var block = BlockBegin + "\n" + blockContent.Trim('\n') + "\n" + BlockEnd + "\n";
        if (existing is null)
        {
            return block + (seedTail ?? string.Empty);
        }

        // The markers count only as whole lines outside fenced code, so a team's sentence or example
        // that mentions them is never taken for the block.
        var lines = existing.Split('\n');
        var begins = new List<int>();
        var ends = new List<int>();
        var fence = (string?)null;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            var fenceMark = line.StartsWith("```", StringComparison.Ordinal) ? "```" : line.StartsWith("~~~", StringComparison.Ordinal) ? "~~~" : null;
            if (fenceMark is not null)
            {
                fence = fence is null ? fenceMark : fence == fenceMark ? null : fence;
                continue;
            }

            if (fence is not null)
            {
                continue;
            }

            if (line.StartsWith(BlockBeginPrefix, StringComparison.Ordinal) && line.EndsWith("-->", StringComparison.Ordinal))
            {
                begins.Add(i);
            }
            else if (line == BlockEnd)
            {
                ends.Add(i);
            }
        }

        if (begins.Count == 0 && ends.Count == 0)
        {
            // An existing file without the block: the block goes first, the team's content stays below.
            return block + "\n" + existing;
        }

        if (begins.Count != 1 || ends.Count != 1 || ends[0] < begins[0])
        {
            throw new FormatException(
                $"expected one '{BlockBeginPrefix} … -->' line followed by one '{BlockEnd}' line, found {begins.Count} begin and {ends.Count} end line(s).");
        }

        var before = string.Join('\n', lines[..begins[0]]);
        var after = string.Join('\n', lines[(ends[0] + 1)..]);
        return (begins[0] > 0 ? before + "\n" : string.Empty) + block + after;
    }

    private static string FillProjectSetup(string content, AiSyncOptions options)
    {
        var (logic, tests) = AiProjectDiscovery.Find(options.RootDirectory);

        return content
            .Replace("{{LogicProject}}", options.LogicProject ?? logic ?? "<path to the Logic project>", StringComparison.Ordinal)
            .Replace("{{TestsProject}}", options.TestsProject ?? tests ?? "<path to the test project>", StringComparison.Ordinal);
    }

    /// <summary>
    /// The full path of <paramref name="relativePath"/> under <paramref name="root"/>. Refuses a path
    /// that leaves the root, or that passes through a symbolic link or junction below it: a committed
    /// link (for example .pillaro pointing elsewhere) would otherwise send writes and removals outside
    /// the solution.
    /// </summary>
    private static string FullPath(string root, string relativePath)
    {
        var rootFull = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        // A drive root (C:\) keeps its separator after trimming.
        var rootPrefix = Path.EndsInDirectorySeparator(rootFull) ? rootFull : rootFull + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(rootFull, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        if (!full.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) || full.Length == rootPrefix.Length)
        {
            throw new InvalidOperationException($"Refusing '{relativePath}': it is outside the solution root {rootFull}.");
        }

        var current = rootFull;
        foreach (var segment in full[rootPrefix.Length..].Split(Path.DirectorySeparatorChar))
        {
            current = Path.Combine(current, segment);
            FileSystemInfo entry = Directory.Exists(current) ? new DirectoryInfo(current) : new FileInfo(current);
            if (entry.Exists && (entry.LinkTarget is not null || entry.Attributes.HasFlag(FileAttributes.ReparsePoint)))
            {
                throw new InvalidOperationException(
                    $"Refusing '{relativePath}': {current} is a symbolic link or junction. ai-sync writes only real folders and files inside the solution.");
            }
        }

        return full;
    }

    private static IReadOnlyList<string> ReadManifest(string root)
    {
        var text = AiText.ReadOrNull(FullPath(root, AiInstructionLayout.ManifestPath));
        if (text is null)
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<AiManifest>(text)?.Files ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static string ManifestText(IEnumerable<string> files)
    {
        var manifest = new AiManifest("pillaro-dv ai-sync", files.ToList());
        return AiText.Normalize(JsonSerializer.Serialize(manifest, ManifestJson)) + "\n";
    }

    // No version: the files are the same in every solution synced from one package version, so the
    // manifest stays unchanged in a template snapshot and in a solution.
    private sealed record AiManifest(string Generator, List<string> Files);
}
