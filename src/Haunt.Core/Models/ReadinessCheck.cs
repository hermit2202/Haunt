namespace Haunt.Core.Models;

/// <summary>Условие готовности шага: что и сколько ждать перед следующим шагом.</summary>
public sealed class ReadinessCheck
{
    public ReadinessKind Kind { get; set; } = ReadinessKind.None;

    /// <summary>Хост для проверки порта.</summary>
    public string Host { get; set; } = "127.0.0.1";

    /// <summary>Порт для проверки.</summary>
    public int Port { get; set; }

    /// <summary>Имя процесса (без .exe) для проверки.</summary>
    public string ProcessName { get; set; } = string.Empty;

    /// <summary>Адрес для HTTP-проверки.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>Пауза в миллисекундах для режима Delay.</summary>
    public int DelayMs { get; set; } = 1000;

    /// <summary>Сколько всего ждать готовности, миллисекунды.</summary>
    public int TimeoutMs { get; set; } = 30000;

    /// <summary>Интервал между попытками, миллисекунды.</summary>
    public int PollIntervalMs { get; set; } = 400;

    public ReadinessCheck Clone() => (ReadinessCheck)MemberwiseClone();
}
