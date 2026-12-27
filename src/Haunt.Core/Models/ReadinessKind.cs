namespace Haunt.Core.Models;

/// <summary>Как понять, что шаг действительно «поднялся» и можно идти дальше.</summary>
public enum ReadinessKind
{
    /// <summary>Не ждать ничего.</summary>
    None,

    /// <summary>Просто подождать фиксированное время.</summary>
    Delay,

    /// <summary>Ждать, пока начнёт отвечать TCP-порт (прокси, локальный сервер).</summary>
    TcpPort,

    /// <summary>Ждать появления процесса с указанным именем.</summary>
    Process,

    /// <summary>Ждать успешного ответа по HTTP (проверка, что сеть/VPN поднялись).</summary>
    HttpOk
}
