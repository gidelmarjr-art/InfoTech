using System;
using InfoTech.Sensors;
using InfoTech.Settings;

namespace InfoTech.Alerts;

/// <summary>
/// Detecta a entrada de uma temperatura na faixa de alerta usando somente os snapshots já lidos.
/// Não possui timer: o chamador o avalia junto da atualização normal dos sensores.
/// </summary>
internal sealed class TemperatureAlertMonitor
{
    // Evita repetição quando a leitura oscila exatamente no limite configurado.
    private const float ResetHysteresisCelsius = 2f;

    private bool _cpuAlertActive;
    private bool _gpuAlertActive;

    /// <summary>Retorna um alerta apenas na transição para a faixa alta; caso contrário, <see langword="null"/>.</summary>
    public TemperatureAlert? Evaluate(SensorSnapshot snapshot, AlertSettings settings)
    {
        if (!settings.TemperatureNotificationsEnabled)
        {
            Reset();
            return null;
        }

        bool cpuCrossed = UpdateState(snapshot.CpuTempC, settings.TempWarnC, ref _cpuAlertActive);
        bool gpuCrossed = UpdateState(snapshot.GpuTempC, settings.TempWarnC, ref _gpuAlertActive);
        if (!cpuCrossed && !gpuCrossed)
        {
            return null;
        }

        string sensors = cpuCrossed && gpuCrossed ? "CPU e GPU" : cpuCrossed ? "CPU" : "GPU";
        float temperature = Math.Max(cpuCrossed ? snapshot.CpuTempC!.Value : float.MinValue,
            gpuCrossed ? snapshot.GpuTempC!.Value : float.MinValue);
        return new TemperatureAlert(sensors, temperature, settings.TempWarnC);
    }

    public void Reset()
    {
        _cpuAlertActive = false;
        _gpuAlertActive = false;
    }

    private static bool UpdateState(float? temperature, int threshold, ref bool alertActive)
    {
        if (temperature is not float value)
        {
            alertActive = false;
            return false;
        }

        if (value <= threshold - ResetHysteresisCelsius)
        {
            alertActive = false;
        }

        if (value < threshold || alertActive)
        {
            return false;
        }

        alertActive = true;
        return true;
    }
}

/// <summary>Dados mínimos necessários para exibir a notificação nativa.</summary>
internal readonly record struct TemperatureAlert(string Sensors, float TemperatureCelsius, int ThresholdCelsius);
