using System.Text;

namespace Pillaro.Dataverse.PluginFramework.Cli.AiInstructions;

/// <summary>How a team's file is stored, so rewriting its block keeps the rest of the file byte for byte.</summary>
internal sealed record AiTextFormat(bool Bom, bool Crlf);

/// <summary>A team's file: its text with LF line endings, and how it is stored.</summary>
internal sealed record AiTeamFile(string Text, AiTextFormat Format);

internal static class AiText
{
    public static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Line endings as LF, so a checkout with CRLF does not count as a change.</summary>
    public static string Normalize(string text)
    {
        return text.Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    public static string? ReadOrNull(string path)
    {
        return File.Exists(path) ? Normalize(File.ReadAllText(path)) : null;
    }

    /// <summary>
    /// Reads a file the team owns (AGENTS.md, CLAUDE.md, copilot-instructions.md). Refuses a file that is
    /// not UTF-8: decoding it anyway would replace every accented character for good.
    /// </summary>
    public static AiTeamFile? ReadTeamFile(string path, string displayPath)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var bytes = File.ReadAllBytes(path);
        var bom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        string text;
        try
        {
            text = StrictUtf8.GetString(bytes, bom ? 3 : 0, bytes.Length - (bom ? 3 : 0));
        }
        catch (DecoderFallbackException)
        {
            throw new InvalidOperationException(
                $"{displayPath} is not UTF-8 text. Save it as UTF-8 and run ai-sync again; nothing was changed.");
        }

        return new AiTeamFile(Normalize(text), new AiTextFormat(bom, text.Contains("\r\n", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Writes <paramref name="content"/> (LF line endings) in <paramref name="format"/>, or UTF-8 without
    /// BOM and with LF when there is none. Written to a temporary file first, so a failure never leaves
    /// a truncated file behind.
    /// </summary>
    public static void Write(string path, string content, AiTextFormat? format = null)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var text = format?.Crlf == true ? content.Replace("\n", "\r\n", StringComparison.Ordinal) : content;
        var bytes = Utf8NoBom.GetBytes(text);
        if (format?.Bom == true)
        {
            bytes = [0xEF, 0xBB, 0xBF, .. bytes];
        }

        var temporary = path + ".ai-sync.tmp";
        File.WriteAllBytes(temporary, bytes);
        File.Move(temporary, path, overwrite: true);
    }
}
