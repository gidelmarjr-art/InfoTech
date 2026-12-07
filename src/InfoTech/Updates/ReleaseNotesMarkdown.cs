using System;
using System.Collections.Generic;

namespace InfoTech.Updates;

/// <summary>Converte o subconjunto útil de Markdown das notas de Release em blocos leves para a UI nativa.</summary>
internal static class ReleaseNotesMarkdown
{
    public static IReadOnlyList<ReleaseNotesBlock> Parse(string? markdown)
    {
        string source = string.IsNullOrWhiteSpace(markdown)
            ? "Esta Release não inclui notas adicionais."
            : markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        string[] lines = source.Split('\n');
        var blocks = new List<ReleaseNotesBlock>(lines.Length);

        foreach (string rawLine in lines)
        {
            string line = rawLine.TrimEnd();
            if (line.Length == 0)
            {
                blocks.Add(new ReleaseNotesBlock(ReleaseNotesBlockStyle.Spacer, string.Empty, []));
                continue;
            }

            if (IsSeparator(line))
            {
                blocks.Add(new ReleaseNotesBlock(ReleaseNotesBlockStyle.Separator, string.Empty, []));
                continue;
            }

            int headingLength = 0;
            while (headingLength < line.Length && line[headingLength] == '#')
            {
                headingLength++;
            }

            if (headingLength is > 0 and <= 6 && headingLength < line.Length && line[headingLength] == ' ')
            {
                blocks.Add(new ReleaseNotesBlock(ReleaseNotesBlockStyle.Heading, string.Empty, ParseRuns(line[(headingLength + 1)..].Trim())));
                continue;
            }

            if (TryGetListPrefix(line, out string prefix, out string content))
            {
                blocks.Add(new ReleaseNotesBlock(ReleaseNotesBlockStyle.ListItem, prefix, ParseRuns(content)));
                continue;
            }

            if (line.StartsWith("> ", StringComparison.Ordinal))
            {
                blocks.Add(new ReleaseNotesBlock(ReleaseNotesBlockStyle.Quote, "│ ", ParseRuns(line[2..])));
                continue;
            }

            blocks.Add(new ReleaseNotesBlock(ReleaseNotesBlockStyle.Paragraph, string.Empty, ParseRuns(line)));
        }

        return blocks;
    }

    private static bool IsSeparator(string line)
    {
        if (line.Length < 3)
        {
            return false;
        }

        char marker = line[0];
        return (marker is '-' or '*' or '_') && line.Trim(marker).Length == 0;
    }

    private static bool TryGetListPrefix(string line, out string prefix, out string content)
    {
        if (line.Length >= 2 && line[1] == ' ' && line[0] is '-' or '*' or '+')
        {
            prefix = "• ";
            content = line[2..];
            return true;
        }

        int index = 0;
        while (index < line.Length && char.IsDigit(line[index]))
        {
            index++;
        }

        if (index > 0 && index + 1 < line.Length && line[index] == '.' && line[index + 1] == ' ')
        {
            prefix = line[..(index + 2)];
            content = line[(index + 2)..];
            return true;
        }

        prefix = string.Empty;
        content = string.Empty;
        return false;
    }

    private static IReadOnlyList<ReleaseNotesRun> ParseRuns(string text)
    {
        var runs = new List<ReleaseNotesRun>();
        int position = 0;
        int plainStart = 0;

        while (position < text.Length)
        {
            if (TryReadStyledRun(text, position, "**", out int end, out string? content)
                || TryReadStyledRun(text, position, "__", out end, out content)
                || TryReadStyledRun(text, position, "`", out end, out content)
                || TryReadStyledRun(text, position, "*", out end, out content)
                || TryReadStyledRun(text, position, "_", out end, out content))
            {
                AddNormalRun(runs, text, plainStart, position);
                runs.Add(new ReleaseNotesRun(content!, GetRunStyle(text, position)));
                position = end;
                plainStart = position;
                continue;
            }

            position++;
        }

        AddNormalRun(runs, text, plainStart, text.Length);
        return runs;
    }

    private static ReleaseNotesRunStyle GetRunStyle(string text, int position) => text[position] switch
    {
        '`' => ReleaseNotesRunStyle.Code,
        '*' or '_' when position + 1 < text.Length && text[position + 1] == text[position] => ReleaseNotesRunStyle.Bold,
        _ => ReleaseNotesRunStyle.Italic,
    };

    private static bool TryReadStyledRun(
        string text,
        int position,
        string marker,
        out int end,
        out string? content)
    {
        end = position;
        content = null;
        if (!text.AsSpan(position).StartsWith(marker, StringComparison.Ordinal))
        {
            return false;
        }

        int contentStart = position + marker.Length;
        int closing = text.IndexOf(marker, contentStart, StringComparison.Ordinal);
        if (closing <= contentStart)
        {
            return false;
        }

        content = text[contentStart..closing];
        end = closing + marker.Length;
        return true;
    }

    private static void AddNormalRun(List<ReleaseNotesRun> runs, string text, int start, int end)
    {
        if (end > start)
        {
            runs.Add(new ReleaseNotesRun(text[start..end], ReleaseNotesRunStyle.Normal));
        }
    }
}

internal sealed record ReleaseNotesBlock(ReleaseNotesBlockStyle Style, string Prefix, IReadOnlyList<ReleaseNotesRun> Runs);

internal sealed record ReleaseNotesRun(string Text, ReleaseNotesRunStyle Style);

internal enum ReleaseNotesBlockStyle
{
    Paragraph,
    Heading,
    ListItem,
    Quote,
    Separator,
    Spacer,
}

internal enum ReleaseNotesRunStyle
{
    Normal,
    Bold,
    Italic,
    Code,
}
