using System.Diagnostics;
using Haunt.Core.Models;

namespace Haunt.Core.Services;

/// <summary>Проверка «а не запущено ли это уже».</summary>
public interface IProcessProbe
{
    bool IsRunning(string processName);
}

public sealed class ProcessProbe : IProcessProbe
{
    public bool IsRunning(string processName) => ProcessHelper.IsRunning(processName);
}

public static class ProcessHelper
{
    public static bool IsRunning(string processName)
    {
        var name = Normalize(processName);
        if (name.Length == 0)
        {
            return false;
        }

        Process[] found;
        try
        {
            found = Process.GetProcessesByName(name);
        }
        catch (Exception)
        {
            return false;
        }

        try
        {
            return found.Length > 0;
        }
        finally
        {
            foreach (var process in found)
            {
                process.Dispose();
            }
        }
    }

    /// <summary>Имя процесса, выведенное из пути к exe, если пользователь не задал его вручную.</summary>
    public static string GuessProcessName(LaunchStep step)
    {
        if (step.Kind != StepKind.Executable || string.IsNullOrWhiteSpace(step.Target))
        {
            return string.Empty;
        }

        try
        {
            return Path.GetFileNameWithoutExtension(step.Target.Trim());
        }
        catch (ArgumentException)
        {
            return string.Empty;
        }
    }

    private static string Normalize(string processName)
    {
        var name = (processName ?? string.Empty).Trim();
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^4];
        }

        return name;
    }
}
