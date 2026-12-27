using System;
using Microsoft.Win32;

namespace Haunt.App.Services;

/// <summary>Автозапуск через ключ реестра HKCU\...\Run — без задач планировщика и прав администратора.</summary>
public static class StartupManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Haunt";

    /// <summary>Имена, под которыми приложение регистрировалось до переименований.</summary>
    private static readonly string[] LegacyValueNames = ["HotkeyLauncher", "Keystart"];

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) is not null;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static void Apply(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
            if (key is null)
            {
                return;
            }

            foreach (var legacy in LegacyValueNames)
            {
                key.DeleteValue(legacy, throwOnMissingValue: false);
            }

            if (enabled)
            {
                var path = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(path))
                {
                    key.SetValue(ValueName, "\"" + path + "\"");
                }
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
        catch (Exception)
        {
            // Автозапуск — приятный бонус, а не повод уронить приложение.
        }
    }
}
