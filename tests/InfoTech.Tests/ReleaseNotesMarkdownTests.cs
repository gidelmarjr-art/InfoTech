using System.Linq;
using InfoTech.Updates;
using Xunit;

namespace InfoTech.Tests;

public sealed class ReleaseNotesMarkdownTests
{
    [Fact]
    public void Parse_FormatsHeadingsListsAndInlineStyles()
    {
        var blocks = ReleaseNotesMarkdown.Parse("## Novidades\n\n- **Alertas** com `baixo custo`\n> Informação importante");

        Assert.Equal(4, blocks.Count);
        Assert.Equal(ReleaseNotesBlockStyle.Heading, blocks[0].Style);
        Assert.Equal("Novidades", blocks[0].Runs.Single().Text);
        Assert.Equal(ReleaseNotesBlockStyle.Spacer, blocks[1].Style);
        Assert.Equal(ReleaseNotesBlockStyle.ListItem, blocks[2].Style);
        Assert.Equal("• ", blocks[2].Prefix);
        Assert.Contains(blocks[2].Runs, run => run.Text == "Alertas" && run.Style == ReleaseNotesRunStyle.Bold);
        Assert.Contains(blocks[2].Runs, run => run.Text == "baixo custo" && run.Style == ReleaseNotesRunStyle.Code);
        Assert.Equal(ReleaseNotesBlockStyle.Quote, blocks[3].Style);
    }

    [Fact]
    public void Parse_KeepsUnclosedMarkdownAsPlainText()
    {
        ReleaseNotesBlock block = ReleaseNotesMarkdown.Parse("Texto com **marcador aberto").Single();

        Assert.Equal(ReleaseNotesBlockStyle.Paragraph, block.Style);
        Assert.Equal("Texto com **marcador aberto", block.Runs.Single().Text);
        Assert.Equal(ReleaseNotesRunStyle.Normal, block.Runs.Single().Style);
    }
}
