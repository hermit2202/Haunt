namespace Haunt.Core.Models;

/// <summary>Что именно запускает шаг.</summary>
public enum StepKind
{
    /// <summary>Обычный exe-файл или ярлык.</summary>
    Executable,

    /// <summary>Ссылка — откроется в браузере по умолчанию.</summary>
    Url,

    /// <summary>Приложение из Microsoft Store, задаётся через AUMID.</summary>
    StoreApp,

    /// <summary>Задача из планировщика Windows — способ запустить что-то от админа без UAC.</summary>
    ScheduledTask
}
