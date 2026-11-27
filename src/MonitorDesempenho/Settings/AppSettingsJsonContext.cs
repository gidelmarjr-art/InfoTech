using System.Text.Json;
using System.Text.Json.Serialization;

namespace MonitorDesempenho.Settings;

/// <summary>
/// Serialização gerada em tempo de compilação: evita reflexão em tempo de execução
/// (menos código carregado na memória e abertura mais rápida).
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    WriteIndented = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class AppSettingsJsonContext : JsonSerializerContext
{
}
