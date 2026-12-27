using System;
using System.Collections.ObjectModel;
using System.Linq;
using Haunt.Core.Models;
using Haunt.Core.Services;

namespace Haunt.App.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private readonly AppConfig _config;
    private readonly ConfigStore _store;

    private ScenarioViewModel? _selectedScenario;
    private StepViewModel? _selectedStep;
    private string _status = string.Empty;

    public SettingsViewModel(AppConfig config, ConfigStore store)
    {
        _config = config;
        _store = store;

        Scenarios = new ObservableCollection<ScenarioViewModel>(
            config.Scenarios.Select(scenario => new ScenarioViewModel(scenario)));

        SelectedScenario = Scenarios.FirstOrDefault();
        SelectedStep = SelectedScenario?.Steps.FirstOrDefault();

        AddScenarioCommand = new RelayCommand(_ => AddScenario());
        RemoveScenarioCommand = new RelayCommand(_ => RemoveScenario(), _ => SelectedScenario is not null);
        AddStepCommand = new RelayCommand(_ => AddStep(), _ => SelectedScenario is not null);
        RemoveStepCommand = new RelayCommand(_ => RemoveStep(), _ => SelectedStep is not null);
        MoveStepUpCommand = new RelayCommand(_ => MoveStep(-1), _ => CanMoveStep(-1));
        MoveStepDownCommand = new RelayCommand(_ => MoveStep(1), _ => CanMoveStep(1));
        SaveCommand = new RelayCommand(_ => Save());
        RunNowCommand = new RelayCommand(_ => RunNow(), _ => SelectedScenario is not null);
    }

    public ObservableCollection<ScenarioViewModel> Scenarios { get; }

    public RelayCommand AddScenarioCommand { get; }

    public RelayCommand RemoveScenarioCommand { get; }

    public RelayCommand AddStepCommand { get; }

    public RelayCommand RemoveStepCommand { get; }

    public RelayCommand MoveStepUpCommand { get; }

    public RelayCommand MoveStepDownCommand { get; }

    public RelayCommand SaveCommand { get; }

    public RelayCommand RunNowCommand { get; }

    /// <summary>Поднимается после сохранения — приложение перерегистрирует комбинации.</summary>
    public event EventHandler? Saved;

    /// <summary>Пользователь нажал «Запустить сейчас».</summary>
    public event EventHandler<Scenario>? RunRequested;

    public ScenarioViewModel? SelectedScenario
    {
        get => _selectedScenario;
        set
        {
            if (SetProperty(ref _selectedScenario, value))
            {
                SelectedStep = value?.Steps.FirstOrDefault();
            }
        }
    }

    public StepViewModel? SelectedStep
    {
        get => _selectedStep;
        set => SetProperty(ref _selectedStep, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public bool RunAtStartup
    {
        get => _config.RunAtStartup;
        set
        {
            if (_config.RunAtStartup == value)
            {
                return;
            }

            _config.RunAtStartup = value;
            OnPropertyChanged();
        }
    }

    public bool ShowNotifications
    {
        get => _config.ShowNotifications;
        set
        {
            if (_config.ShowNotifications == value)
            {
                return;
            }

            _config.ShowNotifications = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Густота тумана. Окно меняется сразу, в конфиг попадает по «Сохранить».</summary>
    public double FogOpacity
    {
        get => _config.FogOpacity;
        set
        {
            var clamped = Math.Clamp(value, 0.2, 0.95);
            if (Math.Abs(_config.FogOpacity - clamped) < 0.0001)
            {
                return;
            }

            _config.FogOpacity = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FogOpacityText));
        }
    }

    public string FogOpacityText => $"{Math.Round(_config.FogOpacity * 100)} %";

    public string ConfigPath => _store.FilePath;

    public void Save()
    {
        _config.Scenarios.Clear();
        foreach (var scenario in Scenarios)
        {
            scenario.SyncStepsToModel();
            _config.Scenarios.Add(scenario.Model);
        }

        try
        {
            _store.Save(_config);
            Status = "Сохранено";
            Saved?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            Status = "Не удалось сохранить: " + ex.Message;
        }
    }

    private void RunNow()
    {
        if (SelectedScenario is null)
        {
            return;
        }

        // Запускаем ровно то, что сейчас на экране, даже если изменения ещё не сохранены.
        SelectedScenario.SyncStepsToModel();
        RunRequested?.Invoke(this, SelectedScenario.Model);
    }

    private void AddScenario()
    {
        var scenario = new ScenarioViewModel(new Scenario());
        Scenarios.Add(scenario);
        SelectedScenario = scenario;
    }

    private void RemoveScenario()
    {
        if (SelectedScenario is null)
        {
            return;
        }

        var index = Scenarios.IndexOf(SelectedScenario);
        Scenarios.Remove(SelectedScenario);
        SelectedScenario = Scenarios.Count == 0
            ? null
            : Scenarios[Math.Min(index, Scenarios.Count - 1)];
    }

    private void AddStep()
    {
        if (SelectedScenario is null)
        {
            return;
        }

        var step = new StepViewModel(new LaunchStep());
        SelectedScenario.Steps.Add(step);
        SelectedStep = step;
    }

    private void RemoveStep()
    {
        if (SelectedScenario is null || SelectedStep is null)
        {
            return;
        }

        var index = SelectedScenario.Steps.IndexOf(SelectedStep);
        SelectedScenario.Steps.Remove(SelectedStep);
        SelectedStep = SelectedScenario.Steps.Count == 0
            ? null
            : SelectedScenario.Steps[Math.Min(index, SelectedScenario.Steps.Count - 1)];
    }

    private bool CanMoveStep(int offset)
    {
        if (SelectedScenario is null || SelectedStep is null)
        {
            return false;
        }

        var target = SelectedScenario.Steps.IndexOf(SelectedStep) + offset;
        return target >= 0 && target < SelectedScenario.Steps.Count;
    }

    private void MoveStep(int offset)
    {
        if (!CanMoveStep(offset) || SelectedScenario is null || SelectedStep is null)
        {
            return;
        }

        var index = SelectedScenario.Steps.IndexOf(SelectedStep);
        SelectedScenario.Steps.Move(index, index + offset);
        SelectedStep = SelectedScenario.Steps[index + offset];
    }
}
