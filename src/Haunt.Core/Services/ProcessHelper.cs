using System.Diagnostics;
using Haunt.Core.Models;

namespace Haunt.Core.Services;

/// <summary>Проверка «а не запущено ли это уже».</summary>
public interface IProcessProbe
{
    bool IsRunning(string processName);
}

/// <summary>
/// Проверяет по снимку списка процессов, который живёт секунду. GetProcessesByName
/// каждый раз перебирает и создаёт объекты для всех процессов системы — при восьми
/// шагах это восемь полных переборов подряд вместо одного.
/// </summary>
public sealed class ProcessProbe : IProcessProbe
{
    private const long SnapshotLifetimeMs = 1000;

    private readonly object _sync = new();
    private HashSet<string>? _snapshot;
    private long _snapshotTakenAt;

    public bool IsRunning(string processName)
    {
        var name = ProcessHelper.Normalize(processName);
        if (name.Length == 0)
        {
            return false;
        }

        lock (_sync)
        {
            var now = Environment.TickCount64;
            if (_snapshot is null || now - _snapshotTakenAt > SnapshotLifetimeMs)
            {
                _snapshot = TakeSnapshot();
                _snapshotTakenAt = now;
            }

            return _snapshot.Contains(name);
        }
    }

    private static HashSet<string> TakeSnapshot()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        Process[] processes;
        try
        {
            processes = Process.GetProcesses();
        }
        catch (Exception)
        {
            return names;
        }

        foreach (var process in processes)
        {
            try
            {
                names.Add(process.ProcessName);
            }
            catch (Exception)
            {
                // Процесс мог завершиться между перечислением и чтением имени.
            }
            finally
            {
                process.Dispose();
            }
        }

        return names;
    }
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

    internal static string Normalize(string processName)
    {
        var name = (processName ?? string.Empty).Trim();
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^4];
        }

        return name;
    }
}
