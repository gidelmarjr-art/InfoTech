namespace InfoTech.Runtime;

/// <summary>Contrato para que cada host descreva recursos disponíveis sem consultar hardware em loop.</summary>
internal interface IPlatformCapabilities
{
    PlatformCapability Get(PlatformFeature feature);
}
