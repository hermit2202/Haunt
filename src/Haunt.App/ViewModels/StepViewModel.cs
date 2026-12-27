using System.Collections.Generic;
using Haunt.Core.Models;

namespace Haunt.App.ViewModels;

public sealed class StepViewModel : ObservableObject
{
    private static readonly NamedValue<StepKind>[] Kinds =
    [
        new(StepKind.Executable, "Программа или ярлык"),
        new(StepKind.Url, "Ссылка в браузере"),
        new(StepKind.StoreApp, "Приложение из Microsoft Store"),
        new(StepKind.ScheduledTask, "Задача планировщика (запуск от админа)")
    ];

    private static readonly NamedValue<ReadinessKind>[] Waits =
    [
        new(ReadinessKind.None, "Не ждать"),
        new(ReadinessKind.Delay, "Подождать заданное время"),
        new(ReadinessKind.TcpPort, "Ждать, пока откроется порт"),
        new(ReadinessKind.Process, "Ждать появления процесса"),
        new(ReadinessKind.HttpOk, "Ждать ответа по адресу")
    ];

    private int _number;

    public StepViewModel(LaunchStep model)
    {
        Model = model;
    }

    /// <summary>Порядковый номер шага в сценарии, начиная с 1.</summary>
    public int Number
    {
        get => _number;
        set => SetProperty(ref _number, value);
    }

    public LaunchStep Model { get; }

    public IReadOnlyList<NamedValue<StepKind>> KindOptions => Kinds;

    public IReadOnlyList<NamedValue<ReadinessKind>> WaitOptions => Waits;

    public string Name
    {
        get => Model.Name;
        set
        {
            if (Model.Name == value)
            {
                return;
            }

            Model.Name = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Title));
        }
    }

    public bool Enabled
    {
        get => Model.Enabled;
        set
        {
            if (Model.Enabled == value)
            {
                return;
            }

            Model.Enabled = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Title));
        }
    }

    public StepKind Kind
    {
        get => Model.Kind;
        set
        {
            if (Model.Kind == value)
            {
                return;
            }

            Model.Kind = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(TargetHint));
            OnPropertyChanged(nameof(IsExecutable));
            OnPropertyChanged(nameof(KindGlyph));
            OnPropertyChanged(nameof(KindShort));
        }
    }

    public string Target
    {
        get => Model.Target;
        set
        {
            if (Model.Target == value)
            {
                return;
            }

            Model.Target = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(TargetDisplay));
        }
    }

    public string Arguments
    {
        get => Model.Arguments;
        set
        {
            if (Model.Arguments == value)
            {
                return;
            }

            Model.Arguments = value;
            OnPropertyChanged();
        }
    }

    public string WorkingDirectory
    {
        get => Model.WorkingDirectory;
        set
        {
            if (Model.WorkingDirectory == value)
            {
                return;
            }

            Model.WorkingDirectory = value;
            OnPropertyChanged();
        }
    }

    public bool SkipIfRunning
    {
        get => Model.SkipIfRunning;
        set
        {
            if (Model.SkipIfRunning == value)
            {
                return;
            }

            Model.SkipIfRunning = value;
            OnPropertyChanged();
        }
    }

    public string ProcessNameForCheck
    {
        get => Model.ProcessNameForCheck;
        set
        {
            if (Model.ProcessNameForCheck == value)
            {
                return;
            }

            Model.ProcessNameForCheck = value;
            OnPropertyChanged();
        }
    }

    public ReadinessKind WaitKind
    {
        get => Model.Readiness.Kind;
        set
        {
            if (Model.Readiness.Kind == value)
            {
                return;
            }

            Model.Readiness.Kind = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShowDelay));
            OnPropertyChanged(nameof(ShowTcp));
            OnPropertyChanged(nameof(ShowProcess));
            OnPropertyChanged(nameof(ShowUrl));
            OnPropertyChanged(nameof(ShowTimeout));
            OnPropertyChanged(nameof(WaitSummary));
            OnPropertyChanged(nameof(HasWait));
        }
    }

    public string WaitHost
    {
        get => Model.Readiness.Host;
        set
        {
            if (Model.Readiness.Host == value)
            {
                return;
            }

            Model.Readiness.Host = value;
            OnPropertyChanged();
        }
    }

    public int WaitPort
    {
        get => Model.Readiness.Port;
        set
        {
            if (Model.Readiness.Port == value)
            {
                return;
            }

            Model.Readiness.Port = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(WaitSummary));
        }
    }

    public string WaitProcessName
    {
        get => Model.Readiness.ProcessName;
        set
        {
            if (Model.Readiness.ProcessName == value)
            {
                return;
            }

            Model.Readiness.ProcessName = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(WaitSummary));
        }
    }

    public string WaitUrl
    {
        get => Model.Readiness.Url;
        set
        {
            if (Model.Readiness.Url == value)
            {
                return;
            }

            Model.Readiness.Url = value;
            OnPropertyChanged();
        }
    }

    public int WaitDelayMs
    {
        get => Model.Readiness.DelayMs;
        set
        {
            if (Model.Readiness.DelayMs == value)
            {
                return;
            }

            Model.Readiness.DelayMs = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(WaitSummary));
        }
    }

    public int WaitTimeoutMs
    {
        get => Model.Readiness.TimeoutMs;
        set
        {
            if (Model.Readiness.TimeoutMs == value)
            {
                return;
            }

            Model.Readiness.TimeoutMs = value;
            OnPropertyChanged();
        }
    }

    public string Title => Enabled ? Name : Name + "  (выключен)";

    /// <summary>Значок типа шага из шрифта Segoe Fluent Icons.</summary>
    public string KindGlyph => Kind switch
    {
        StepKind.Url => "\uE774",
        StepKind.StoreApp => "\uE719",
        StepKind.ScheduledTask => "\uE823",
        _ => "\uE756"
    };

    public string KindShort => Kind switch
    {
        StepKind.Url => "Ссылка",
        StepKind.StoreApp => "Store",
        StepKind.ScheduledTask => "Планировщик",
        _ => "Программа"
    };

    public string WaitSummary => WaitKind switch
    {
        ReadinessKind.Delay => $"пауза {WaitDelayMs / 1000.0:0.#} с",
        ReadinessKind.TcpPort => $"порт {WaitPort}",
        ReadinessKind.Process => string.IsNullOrWhiteSpace(WaitProcessName) ? "процесс" : WaitProcessName,
        ReadinessKind.HttpOk => "ответ по HTTP",
        _ => "—"
    };

    public bool HasWait => WaitKind != ReadinessKind.None;

    public string TargetDisplay => string.IsNullOrWhiteSpace(Target) ? "не указано" : Target;

    public bool IsExecutable => Kind == StepKind.Executable;

    public bool ShowDelay => WaitKind == ReadinessKind.Delay;

    public bool ShowTcp => WaitKind == ReadinessKind.TcpPort;

    public bool ShowProcess => WaitKind == ReadinessKind.Process;

    public bool ShowUrl => WaitKind == ReadinessKind.HttpOk;

    public bool ShowTimeout => WaitKind is ReadinessKind.TcpPort or ReadinessKind.Process or ReadinessKind.HttpOk;

    public string TargetHint => Kind switch
    {
        StepKind.Executable => "Полный путь к .exe или .lnk",
        StepKind.Url => "Адрес, например https://github.com",
        StepKind.StoreApp => "AUMID приложения — посмотреть можно командой Get-StartApps в PowerShell",
        StepKind.ScheduledTask => "Имя задачи в планировщике Windows",
        _ => string.Empty
    };
}
