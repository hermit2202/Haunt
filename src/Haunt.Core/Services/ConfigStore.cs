using System.Text.Json;
using System.Text.Json.Serialization;
using Haunt.Core.Models;

namespace Haunt.Core.Services;

/// <summary>Чтение и запись config.json в %APPDATA%\Haunt.</summary>
public sealed class ConfigStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public ConfigStore(string? filePath = null)
        : this(filePath ?? DefaultFilePath(), filePath is null ? FindLegacyFilePath() : null)
    {
    }

    /// <param name="filePath">Где хранить конфиг.</param>
    /// <param name="legacyFilePath">Старое место конфига: если нового файла ещё нет, старый копируется один раз.</param>
    public ConfigStore(string filePath, string? legacyFilePath)
    {
        FilePath = filePath;
        MigrateFrom(legacyFilePath);
    }

    public string FilePath { get; }

    public static string DefaultFilePath()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Haunt");

        return Path.Combine(folder, "config.json");
    }

    /// <summary>
    /// Конфиг от прежних названий приложения: сначала Keystart, затем Hotkey Launcher.
    /// Возвращает первый существующий файл или null.
    /// </summary>
    public static string? FindLegacyFilePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        foreach (var folder in new[] { "Keystart", "HotkeyLauncher" })
        {
            var candidate = Path.Combine(appData, folder, "config.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private void MigrateFrom(string? legacyFilePath)
    {
        if (string.IsNullOrEmpty(legacyFilePath) || File.Exists(FilePath) || !File.Exists(legacyFilePath))
        {
            return;
        }

        try
        {
            var directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Копируем, а не переносим: старая папка остаётся как резервная копия.
            File.Copy(legacyFilePath, FilePath);
        }
        catch (Exception)
        {
            // Не получилось перенести — начнём с конфига по умолчанию, старый файл никуда не денется.
        }
    }

    public AppConfig Load()
    {
        if (!File.Exists(FilePath))
        {
            return AppConfig.CreateDefault();
        }

        try
        {
            var json = File.ReadAllText(FilePath);
            var config = JsonSerializer.Deserialize<AppConfig>(json, Options);
            return config ?? AppConfig.CreateDefault();
        }
        catch (Exception)
        {
            BackupBrokenFile();
            return AppConfig.CreateDefault();
        }
    }

    public void Save(AppConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        var directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Пишем через временный файл, чтобы не потерять конфиг, если запись оборвётся.
        var temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(config, Options));
        File.Move(temp, FilePath, overwrite: true);
    }

    private void BackupBrokenFile()
    {
        try
        {
            File.Move(FilePath, FilePath + ".broken", overwrite: true);
        }
        catch (Exception)
        {
            // Не смогли сохранить испорченный файл — не повод падать.
        }
    }
}
