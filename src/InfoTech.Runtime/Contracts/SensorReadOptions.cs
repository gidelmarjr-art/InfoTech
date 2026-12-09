namespace InfoTech.Runtime;

/// <summary>Leituras opcionais que o host pode solicitar ao provedor de sensores.</summary>
internal readonly record struct SensorReadOptions(bool GpuUsage, bool CpuTemperature, bool GpuTemperature);
