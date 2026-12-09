namespace InfoTech.Settings;

/// <summary>Envelope versionado para backups manuais de configurações do InfoTech.</summary>
internal sealed class SettingsTransferFile
{
    public const string FormatName = "InfoTech settings";

    public string Format { get; set; } = FormatName;

    public int Version { get; set; } = 1;

    public AppSettings? Settings { get; set; }

    public bool IsValid => Format == FormatName && Version == 1 && Settings is not null;
}
