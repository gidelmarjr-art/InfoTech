namespace MonitorDesempenho.Sensors;

/// <summary>
/// Leitura imutável de todos os sensores num instante. Campos nulos significam "sem dado"
/// (o widget mostra "—"; nunca exibir zero no lugar de ausência de leitura).
/// É um struct para não alocar nada no laço de atualização. Temperaturas sempre em °C.
/// </summary>
internal readonly struct SensorSnapshot
{
    public SensorSnapshot(
        float? cpuPercent,
        float? cpuTempC,
        float? gpuPercent,
        float? gpuTempC,
        float? ramPercent,
        float? ramUsedGb)
    {
        CpuPercent = cpuPercent;
        CpuTempC = cpuTempC;
        GpuPercent = gpuPercent;
        GpuTempC = gpuTempC;
        RamPercent = ramPercent;
        RamUsedGb = ramUsedGb;
    }

    public float? CpuPercent { get; }

    public float? CpuTempC { get; }

    public float? GpuPercent { get; }

    public float? GpuTempC { get; }

    public float? RamPercent { get; }

    public float? RamUsedGb { get; }
}
