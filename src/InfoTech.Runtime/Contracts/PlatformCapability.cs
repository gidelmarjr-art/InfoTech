namespace InfoTech.Runtime;

/// <summary>Estado explicável de uma capacidade, sem permitir que um host finja suporte.</summary>
internal readonly record struct PlatformCapability(bool IsAvailable, string Description);
