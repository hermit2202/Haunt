# Haunt

Фоновое приложение для Windows 10/11. По глобальной комбинации клавиш запускает заданный набор программ в нужном порядке.

![Haunt](docs/screenshot.png)

## Возможности

- Несколько сценариев, у каждого своя комбинация клавиш.
- Два режима запуска: весь список за одно нажатие или один шаг за нажатие.
- Ожидание готовности шага перед запуском следующего: открытый TCP-порт, запущенный процесс, успешный HTTP-ответ или фиксированная пауза.
- Типы шагов: exe или ярлык, URL, приложение Microsoft Store, задача планировщика Windows.
- Уже запущенные процессы повторно не открываются.
- Работа в трее, автозапуск вместе с Windows.

## Установка

Скачать последнюю версию со страницы [Releases](https://github.com/hermit2202/Haunt/releases):

| Файл | Требования |
|---|---|
| `Haunt-standalone.exe` | Нет, .NET включён в сборку |
| `Haunt.exe` | [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) |

Файлы не подписаны, поэтому при первом запуске SmartScreen может показать предупреждение. Запуск: «Подробнее» → «Выполнить в любом случае».

## Использование

1. Запустить приложение. Иконка появится в трее, двойной клик открывает настройки.
2. Создать сценарий и задать комбинацию: щёлкнуть по полю и нажать клавиши. Требуется хотя бы один модификатор (Ctrl, Alt, Shift, Win), исключение — F1–F24. Escape очищает поле.
3. Добавить шаги. Для каждого указать тип, цель и условие готовности.
4. Нажать «Сохранить». Комбинация регистрируется в системе после сохранения.

Если комбинацию уже использует другое приложение, под полем появится сообщение об ошибке.

### Типы шагов

| Тип | Цель |
|---|---|
| Программа или ярлык | Путь к `.exe`, `.lnk`, `.bat`. Поддерживаются переменные окружения: `%APPDATA%\...` |
| Ссылка | URL, открывается в браузере по умолчанию |
| Приложение Microsoft Store | AUMID приложения |
| Задача планировщика | Имя задачи в планировщике Windows |

### Условия готовности

| Условие | Параметры |
|---|---|
| Не ждать | — |
| Пауза | Длительность, мс |
| TCP-порт | Хост, порт, таймаут |
| Процесс | Имя процесса без `.exe`, таймаут |
| HTTP | URL, таймаут; ожидается код 2xx |

Если условие не выполнено за отведённое время, сценарий продолжает выполнение со следующего шага.

### Приложения Microsoft Store

Приложения из Store не запускаются по пути к exe. AUMID можно получить в PowerShell:

```powershell
Get-StartApps | Where-Object { $_.Name -like "*Telegram*" }
```

Значение из столбца `AppID` указывается в поле цели. Для проверки «уже запущено» имя процесса нужно задать вручную, например `Telegram`.

### Запуск от имени администратора

Для программ, которым нужны права администратора (например, некоторых VPN-клиентов):

1. Создать задачу в планировщике заданий Windows с включённым параметром «Выполнить с наивысшими правами».
2. Добавить в сценарий шаг типа «Задача планировщика» с именем этой задачи.

Задача запускается через `schtasks /run` без запроса UAC.

## Конфигурация

Настройки хранятся в `%APPDATA%\Haunt\config.json` и могут редактироваться вручную.

```json
{
  "Version": 1,
  "RunAtStartup": true,
  "ShowNotifications": true,
  "FogOpacity": 0.55,
  "Scenarios": [
    {
      "Name": "Утро",
      "Enabled": true,
      "Mode": "RunAll",
      "Hotkey": { "Modifiers": "Control, Alt", "VirtualKey": 13 },
      "Steps": [
        {
          "Name": "Прокси",
          "Kind": "Executable",
          "Target": "C:\\Tools\\proxy.exe",
          "Readiness": { "Kind": "TcpPort", "Host": "127.0.0.1", "Port": 1080, "TimeoutMs": 20000 }
        },
        {
          "Name": "Telegram",
          "Kind": "StoreApp",
          "Target": "TelegramMessengerLLP.TelegramDesktop_t4vj0pshhgkwm!Telegram.TelegramDesktop",
          "ProcessNameForCheck": "Telegram"
        },
        {
          "Name": "GitHub",
          "Kind": "Url",
          "Target": "https://github.com",
          "SkipIfRunning": false
        }
      ]
    }
  ]
}
```

`Mode`: `RunAll` или `StepByStep`. `VirtualKey` — [виртуальный код клавиши](https://learn.microsoft.com/windows/win32/inputdev/virtual-key-codes) Windows.

## Сборка

Требуется [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
git clone https://github.com/hermit2202/Haunt.git
cd Haunt
dotnet build
dotnet run --project src/Haunt.App
```

Тесты:

```bash
dotnet test
```

Сборка одного exe:

```bash
dotnet publish src/Haunt.App -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

## Структура

```
src/
  Haunt.Core/          модели, конфигурация, запуск шагов, ожидание готовности, выполнение сценариев
  Haunt.App/           WPF: окно настроек, трей, регистрация горячих клавиш (WinAPI)
tests/
  Haunt.Core.Tests/    модульные тесты (xUnit)
```

Глобальные комбинации регистрируются через `RegisterHotKey`, сообщения принимаются скрытым окном, поэтому в простое приложение не опрашивает клавиатуру и не нагружает процессор.

Запуск процессов, проверка готовности и проверка запущенных процессов вынесены в интерфейсы `IStepLauncher`, `IReadinessWaiter` и `IProcessProbe`, что позволяет тестировать логику сценариев без запуска реальных процессов.

Зависимости: [WPF UI](https://github.com/lepoco/wpfui) (элементы интерфейса). Шрифты [Manrope](https://github.com/google/fonts/tree/main/ofl/manrope) и [JetBrains Mono](https://github.com/JetBrains/JetBrainsMono) распространяются по SIL Open Font License, тексты лицензий находятся в `src/Haunt.App/Assets/Fonts`.

## Лицензия

[MIT](LICENSE)
