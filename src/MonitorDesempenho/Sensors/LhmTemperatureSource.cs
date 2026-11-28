using System;
using LibreHardwareMonitor.Hardware;

namespace MonitorDesempenho.Sensors;

/// <summary>
/// Temperaturas de CPU e GPU pela LibreHardwareMonitorLib (decisão D-03). ÚNICO arquivo que usa a
/// biblioteca. Habilita no <see cref="Computer"/> somente CPU e/ou GPU (regra de desempenho 4) e
/// atualiza só o hardware que tem o sensor escolhido.
/// Temperatura de CPU exige administrador e o driver PawnIO instalado; sem isso, fica nula ("—").
/// </summary>
internal sealed class LhmTemperatureSource : ITemperatureSource
{
    // Ordem de preferência dos sensores de temperatura da CPU (Intel e AMD).
    private static readonly string[] CpuSensorPreference =
        ["CPU Package", "Core (Tctl/Tdie)", "Core Max", "Core Average"];

    private readonly Computer _computer;
    private readonly IHardware? _cpuHardware;
    private readonly ISensor? _cpuSensor;
    private readonly IHardware? _gpuHardware;
    private readonly ISensor? _gpuSensor;

    public LhmTemperatureSource(bool readCpu, bool readGpu)
    {
        ReadsCpu = readCpu;
        ReadsGpu = readGpu;

        _computer = new Computer
        {
            IsCpuEnabled = readCpu,
            IsGpuEnabled = readGpu,
        };
        _computer.Open();

        // Escolhe os sensores uma única vez; nas leituras não há buscas nem LINQ.
        foreach (IHardware hardware in _computer.Hardware)
        {
            if (readCpu && _cpuSensor is null && hardware.HardwareType == HardwareType.Cpu)
            {
                hardware.Update();
                _cpuSensor = FindCpuSensor(hardware);
                _cpuHardware = _cpuSensor is null ? null : hardware;
            }
            else if (readGpu && IsGpu(hardware.HardwareType))
            {
                // Prefere a GPU dedicada (NVIDIA/AMD); a integrada só se não houver outra com sensor.
                bool isDedicated = hardware.HardwareType != HardwareType.GpuIntel;
                if (_gpuSensor is null || (isDedicated && _gpuHardware?.HardwareType == HardwareType.GpuIntel))
                {
                    hardware.Update();
                    ISensor? sensor = FindGpuSensor(hardware);
                    if (sensor is not null)
                    {
                        _gpuSensor = sensor;
                        _gpuHardware = hardware;
                    }
                }
            }
        }
    }

    public bool ReadsCpu { get; }

    public bool ReadsGpu { get; }

    public void Read(out float? cpuCelsius, out float? gpuCelsius)
    {
        cpuCelsius = null;
        gpuCelsius = null;

        if (_cpuHardware is not null && _cpuSensor is not null)
        {
            _cpuHardware.Update();
            cpuCelsius = Sanitize(_cpuSensor.Value);
        }

        if (_gpuHardware is not null && _gpuSensor is not null)
        {
            _gpuHardware.Update();
            gpuCelsius = Sanitize(_gpuSensor.Value);
        }
    }

    public void Dispose()
    {
        _computer.Close();
    }

    private static bool IsGpu(HardwareType type) =>
        type is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel;

    // Zero ou valores absurdos são tratados como "sem dado" (nunca mostrar 0 no lugar de ausência).
    private static float? Sanitize(float? value) =>
        value is float v && !float.IsNaN(v) && v > 0f && v < 150f ? v : null;

    private static ISensor? FindCpuSensor(IHardware cpu)
    {
        foreach (string preferred in CpuSensorPreference)
        {
            foreach (ISensor sensor in cpu.Sensors)
            {
                if (sensor.SensorType == SensorType.Temperature
                    && string.Equals(sensor.Name, preferred, StringComparison.OrdinalIgnoreCase)
                    && Sanitize(sensor.Value) is not null)
                {
                    return sensor;
                }
            }
        }

        return FindFirstTemperature(cpu);
    }

    private static ISensor? FindGpuSensor(IHardware gpu)
    {
        foreach (ISensor sensor in gpu.Sensors)
        {
            if (sensor.SensorType == SensorType.Temperature
                && string.Equals(sensor.Name, "GPU Core", StringComparison.OrdinalIgnoreCase))
            {
                return sensor;
            }
        }

        return FindFirstTemperature(gpu);
    }

    private static ISensor? FindFirstTemperature(IHardware hardware)
    {
        foreach (ISensor sensor in hardware.Sensors)
        {
            if (sensor.SensorType == SensorType.Temperature && Sanitize(sensor.Value) is not null)
            {
                return sensor;
            }
        }

        return null;
    }
}
