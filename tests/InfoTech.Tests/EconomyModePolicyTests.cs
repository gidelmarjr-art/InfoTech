using InfoTech.Settings;
using Xunit;
namespace InfoTech.Tests;
public sealed class EconomyModePolicyTests
{
    [Fact] public void ActiveOnMains_UsesConfiguredInterval() => Assert.Equal(1000, EconomyModePolicy.GetEffectiveInterval(1000, true, false, true));
    [Fact] public void OnBattery_UsesEconomyInterval() => Assert.Equal(3000, EconomyModePolicy.GetEffectiveInterval(1000, true, true, true));
    [Fact] public void Disabled_DoesNotChangeInterval() => Assert.Equal(1000, EconomyModePolicy.GetEffectiveInterval(1000, false, true, true));
}
