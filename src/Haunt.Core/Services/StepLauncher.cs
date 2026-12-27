using System.Diagnostics;
using Haunt.Core.Models;

namespace Haunt.Core.Services;

/// <summary>Запуск одного шага. Вынесено в интерфейс, чтобы сценарий можно было тестировать без реальных процессов.</summary>
public interface IStepLauncher
{
    void Launch(LaunchStep step);
}

public sealed class ProcessStepLauncher : IStepLauncher
{
    public void Launch(LaunchStep step)
    {
        ArgumentNullException.ThrowIfNull(step);

        var target = Expand(step.Target);
        if (target.Length == 0)
        {
            throw new InvalidOperationException("Не указано, что запускать");
        }

        switch (step.Kind)
        {
            case StepKind.Executable:
                StartShell(target, Expand(step.Arguments), Expand(step.WorkingDirectory));
                break;

            case StepKind.Url:
                StartShell(target, string.Empty, string.Empty);
                break;

            case StepKind.StoreApp:
                // Приложения из Store не запускаются по пути к exe — только через их AUMID.
                StartQuiet("explorer.exe", "shell:AppsFolder\\" + target);
                break;

            case StepKind.ScheduledTask:
                // Задача планировщика с галкой «с наивысшими правами» — запуск от админа без окна UAC.
                StartQuiet("schtasks.exe", $"/run /tn \"{target}\"");
                break;

            default:
                throw new InvalidOperationException($"Неизвестный тип шага: {step.Kind}");
        }
    }

    private static void StartShell(string fileName, string arguments, string workingDirectory)
    {
        var info = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = true
        };

        if (workingDirectory.Length > 0)
        {
            info.WorkingDirectory = workingDirectory;
        }

        using var process = Process.Start(info);
    }

    private static void StartQuiet(string fileName, string arguments)
    {
        var info = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(info);
    }

    private static string Expand(string? value)
    {
        var raw = (value ?? string.Empty).Trim();
        return raw.Length == 0 ? string.Empty : Environment.ExpandEnvironmentVariables(raw);
    }
}
