using System;
using InfoTech.Sensors;

namespace InfoTech.Runtime;

/// <summary>
/// Adaptador de sensores da plataforma. A implementação pode abrir recursos opcionais apenas quando
/// <see cref="Configure"/> os solicitar; o runtime nunca conhece APIs ou bibliotecas do sistema.
/// </summary>
internal interface ISensorProvider : IDisposable
{
    void Configure(SensorReadOptions options);

    void ResetBaseline();

    SensorSnapshot Read();
}
