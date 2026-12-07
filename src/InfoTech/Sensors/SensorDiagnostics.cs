using System;
using InfoTech.Settings;
using InfoTech.Ui;

namespace InfoTech.Sensors;

/// <summary>Explica os pré-requisitos conhecidos de cada leitura sem iniciar sensores adicionais.</summary>
internal static class SensorDiagnostics
{
    public static SensorDiagnostic Describe(string metricId, bool enabled, bool pawnIoInstalled) => metricId switch
    {
        MetricIds.CpuUsage => DescribeNative(
            FluentIcons.Processing,
            "Uso da CPU",
            enabled,
            "A leitura é fornecida nativamente pelo Windows.",
            "Ative esta métrica para mostrar o uso do processador."),
        MetricIds.RamUsage => DescribeNative(
            FluentIcons.Memory,
            "Uso da RAM",
            enabled,
            "A leitura é fornecida nativamente pelo Windows.",
            "Ative esta métrica para mostrar a memória física em uso."),
        MetricIds.GpuUsage => enabled
            ? new SensorDiagnostic(
                FluentIcons.Gpu,
                "Uso da GPU",
                "Usa o contador GPU Engine do driver. Se o widget mostrar —, atualize o driver de vídeo ou verifique se a GPU expõe esse contador.",
                true)
            : Disabled(FluentIcons.Gpu, "Uso da GPU", "Ative esta métrica para acompanhar o motor de GPU mais ocupado."),
        MetricIds.CpuTemp => DescribeCpuTemperature(enabled, pawnIoInstalled),
        MetricIds.GpuTemp => enabled
            ? new SensorDiagnostic(
                FluentIcons.Thermometer,
                "Temperatura da GPU",
                "Depende de um sensor exposto pela GPU e pelo driver. Se o widget mostrar —, atualize o driver; alguns equipamentos não fornecem esse sensor.",
                true)
            : Disabled(FluentIcons.Thermometer, "Temperatura da GPU", "Ative esta métrica para consultar o sensor da GPU."),
        _ => new SensorDiagnostic(FluentIcons.Warning, "Métrica desconhecida", "Esta métrica não é reconhecida pela versão atual do InfoTech.", true),
    };

    private static SensorDiagnostic DescribeNative(string glyph, string title, bool enabled, string available, string disabled) =>
        enabled
            ? new SensorDiagnostic(glyph, title, available, false)
            : Disabled(glyph, title, disabled);

    private static SensorDiagnostic DescribeCpuTemperature(bool enabled, bool pawnIoInstalled)
    {
        if (!enabled)
        {
            return Disabled(FluentIcons.Thermometer, "Temperatura da CPU", "Ative esta métrica para consultar o sensor da CPU.");
        }

        if (!pawnIoInstalled)
        {
            return new SensorDiagnostic(
                FluentIcons.Thermometer,
                "Temperatura da CPU",
                "Indisponível: o driver PawnIO não está instalado. Instale-o e reinicie o widget como administrador.",
                true);
        }

        return new SensorDiagnostic(
            FluentIcons.Thermometer,
            "Temperatura da CPU",
            "O PawnIO está instalado. Para a leitura aparecer, reinicie o widget como administrador pelo menu da bandeja.",
            true);
    }

    private static SensorDiagnostic Disabled(string glyph, string title, string action) =>
        new(glyph, title, "Esta métrica está desativada em Métricas. " + action, true);
}

/// <summary>Texto de disponibilidade exibido pela tela Sobre.</summary>
internal readonly record struct SensorDiagnostic(string Glyph, string Title, string Description, bool IsWarning);
