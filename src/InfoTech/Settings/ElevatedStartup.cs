using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace InfoTech.Settings;

/// <summary>
/// "Iniciar como administrador" ao entrar no Windows (seção 10 do PROJETO): a chave Run não consegue abrir
/// um app elevado sem o aviso do UAC a cada inicialização; uma tarefa agendada com privilégio mais alto
/// consegue. Criar ou remover a tarefa exige administrador, então o Windows pede confirmação uma vez.
/// Só usado pela janela de configurações (processo --settings).
/// </summary>
internal static class ElevatedStartup
{
    public const string TaskName = "InfoTech";

    private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Verdadeiro se a tarefa existe (consultar não exige administrador).</summary>
    public static bool IsEnabled()
    {
        try
        {
            using Process? process = Process.Start(new ProcessStartInfo("schtasks.exe", $"/Query /TN \"{TaskName}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            });

            if (process is null)
            {
                return false;
            }

            process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            return process.WaitForExit((int)CommandTimeout.TotalMilliseconds) && process.ExitCode == 0;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    /// <summary>Cria a tarefa apontando para este executável. Falso se o usuário cancelar o UAC ou der erro.</summary>
    public static bool Enable()
    {
        string? exePath = Environment.ProcessPath;
        if (exePath is null)
        {
            return false;
        }

        string xmlPath = Path.Combine(Path.GetTempPath(), "InfoTech-tarefa.xml");
        try
        {
            // O Agendador de Tarefas espera o XML em UTF-16.
            File.WriteAllText(xmlPath, BuildTaskXml(exePath), Encoding.Unicode);
            return RunElevated($"/Create /TN \"{TaskName}\" /XML \"{xmlPath}\" /F");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            return false;
        }
        finally
        {
            try
            {
                File.Delete(xmlPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Arquivo temporário; o Windows limpa depois.
            }
        }
    }

    /// <summary>Remove a tarefa. Falso se o usuário cancelar o UAC ou der erro.</summary>
    public static bool Disable() => RunElevated($"/Delete /TN \"{TaskName}\" /F");

    private static bool RunElevated(string arguments)
    {
        try
        {
            // Já elevado (ex.: chamado pelo instalador): roda direto, sem novo aviso do UAC.
            var startInfo = Program.IsElevated
                ? new ProcessStartInfo("schtasks.exe", arguments) { UseShellExecute = false, CreateNoWindow = true }
                : new ProcessStartInfo("schtasks.exe", arguments)
                {
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden,
                };

            using Process? process = Process.Start(startInfo);

            return process is not null
                && process.WaitForExit((int)CommandTimeout.TotalMilliseconds)
                && process.ExitCode == 0;
        }
        catch (Win32Exception)
        {
            // O usuário recusou o aviso do UAC.
            return false;
        }
    }

    /// <summary>
    /// Tarefa no login do usuário atual, com privilégio mais alto. Diferente do padrão do Windows, ela
    /// inicia mesmo na bateria e não é encerrada depois de 3 dias (o widget fica aberto o tempo todo).
    /// </summary>
    private static string BuildTaskXml(string exePath)
    {
        string user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name) ?? string.Empty;
        string command = SecurityElement.Escape(exePath) ?? string.Empty;

        return $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.4" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <RegistrationInfo>
                <Description>Inicia o InfoTech como administrador ao entrar no Windows (para mostrar a temperatura da CPU).</Description>
              </RegistrationInfo>
              <Triggers>
                <LogonTrigger>
                  <Enabled>true</Enabled>
                  <UserId>{user}</UserId>
                  <Delay>PT5S</Delay>
                </LogonTrigger>
              </Triggers>
              <Principals>
                <Principal id="Author">
                  <UserId>{user}</UserId>
                  <LogonType>InteractiveToken</LogonType>
                  <RunLevel>HighestAvailable</RunLevel>
                </Principal>
              </Principals>
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <AllowHardTerminate>true</AllowHardTerminate>
                <StartWhenAvailable>false</StartWhenAvailable>
                <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
                <IdleSettings>
                  <StopOnIdleEnd>false</StopOnIdleEnd>
                  <RestartOnIdle>false</RestartOnIdle>
                </IdleSettings>
                <AllowStartOnDemand>true</AllowStartOnDemand>
                <Enabled>true</Enabled>
                <Hidden>false</Hidden>
                <RunOnlyIfIdle>false</RunOnlyIfIdle>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                <Priority>7</Priority>
              </Settings>
              <Actions Context="Author">
                <Exec>
                  <Command>{command}</Command>
                </Exec>
              </Actions>
            </Task>
            """;
    }
}
