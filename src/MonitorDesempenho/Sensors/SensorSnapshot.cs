namespace MonitorDesempenho.Sensors;

/// <summary>
/// Leitura imutável de todos os sensores num instante. Campos nulos significam "sem dado"
/// (o widget mostra "—"; nunca exibir zero no lugar de ausência de leitura).
/// É um struct para não alocar nada no laço de atualização.
/// </summary>
internal readonly struct SensorSnapshot
{
    public SensorSnapshot(float? cpuPercent, float? ramPercent, float? ramUsedGb)
    {
        CpuPercent = cpuPercent;
        RamPercent = ramPercent;
        RamUsedGb = ramUsedGb;
    }

    public float? CpuPercent { get; }

    public float? RamPercent { get; }

    public float? RamUsedGb { get; }

    // Fases 2 e 3: GpuPercent, CpuTempC e GpuTempC.
}
