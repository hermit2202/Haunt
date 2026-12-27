using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Haunt.App.Services;
using Haunt.Core.Models;

namespace Haunt.App.ViewModels;

public sealed class ScenarioViewModel : ObservableObject
{
    private static readonly NamedValue<ScenarioMode>[] Modes =
    [
        new(ScenarioMode.RunAll, "Одно нажатие запускает весь список"),
        new(ScenarioMode.StepByStep, "Каждое нажатие запускает следующий шаг")
    ];

    private string _hotkeyStatus = string.Empty;

    public ScenarioViewModel(Scenario model)
    {
        Model = model;
        Steps = new ObservableCollection<StepViewModel>(model.Steps.Select(step => new StepViewModel(step)));
        Renumber();
        Steps.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(StepCount));
            Renumber();
        };
    }

    private void Renumber()
    {
        for (var index = 0; index < Steps.Count; index++)
        {
            Steps[index].Number = index + 1;
        }
    }

    public Scenario Model { get; }

    public ObservableCollection<StepViewModel> Steps { get; }

    public IReadOnlyList<NamedValue<ScenarioMode>> ModeOptions => Modes;

    public int StepCount => Steps.Count;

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

    public ScenarioMode Mode
    {
        get => Model.Mode;
        set
        {
            if (Model.Mode == value)
            {
                return;
            }

            Model.Mode = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsStepByStep));
        }
    }

    public int StepByStepResetSeconds
    {
        get => Model.StepByStepResetSeconds;
        set
        {
            if (Model.StepByStepResetSeconds == value)
            {
                return;
            }

            Model.StepByStepResetSeconds = value;
            OnPropertyChanged();
        }
    }

    public HotkeyDefinition Hotkey
    {
        get => Model.Hotkey;
        set
        {
            Model.Hotkey = value ?? new HotkeyDefinition();
            OnPropertyChanged();
            OnPropertyChanged(nameof(HotkeyText));
            OnPropertyChanged(nameof(Title));
        }
    }

    public string HotkeyText => HotkeyFormatter.Format(Model.Hotkey);

    public string HotkeyStatus
    {
        get => _hotkeyStatus;
        set
        {
            if (SetProperty(ref _hotkeyStatus, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(HasHotkeyProblem));
            }
        }
    }

    /// <summary>Комбинация не зарегистрировалась — в боковой панели точка станет красной.</summary>
    public bool HasHotkeyProblem => _hotkeyStatus.Length > 0;

    public bool IsStepByStep => Mode == ScenarioMode.StepByStep;

    public string Title => Enabled
        ? $"{Name}  ·  {HotkeyText}"
        : $"{Name}  ·  выключен";

    /// <summary>Переносит порядок и состав шагов из списка интерфейса обратно в модель.</summary>
    public void SyncStepsToModel()
    {
        Model.Steps.Clear();
        foreach (var step in Steps)
        {
            Model.Steps.Add(step.Model);
        }
    }
}
