using InfoTech.Settings;
using Xunit;
namespace InfoTech.Tests;
public sealed class GlobalShortcutCombinationTests
{
    [Fact]
    public void TryParse_ValidCombination_FormatsForUi()
    {
        Assert.True(GlobalShortcutCombination.TryParse("Ctrl+Alt+I", out GlobalShortcutCombination shortcut));
        Assert.Equal("Ctrl + Alt + I", shortcut.DisplayText);
    }
    [Fact]
    public void TryParse_RejectsKeyWithoutModifier() => Assert.False(GlobalShortcutCombination.TryParse("I", out _));
}
