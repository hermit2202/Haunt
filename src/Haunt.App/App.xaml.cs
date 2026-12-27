using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using Haunt.App.Interop;
using Haunt.App.Services;
using Haunt.App.ViewModels;
using Haunt.App.Views;
using Haunt.Core.Models;
using Haunt.Core.Services;
using Wpf.Ui.Appearance;

namespace Haunt.App;

public partial class App : Application
{
    private Mutex? _instanceMutex;
    private ConfigStore _store = null!;
    private AppConfig _config = null!;
    private HotkeyManager _hotkeys = null!;
    private ScenarioRunner _runner = null!;
    private TrayService _tray = null!;
    private SettingsWindow? _settingsWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceMutex = new Mutex(initiallyOwned: true, @"Local\Haunt.SingleInstance", out var isNewInstance);
        if (!isNewInstance)
        {
            MessageBox.Show(
                "Haunt уже запущен — призрак рядом с часами.",
                "Haunt",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(
                "Что-то пошло не так: " + args.Exception.Message,
                "Haunt",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            args.Handled = true;
        };

        // Акцент — светлый «туман»: главная кнопка и тумблеры становятся светло-серыми, а не синими.
        ApplicationAccentColorManager.Apply(Color.FromRgb(0xD6, 0xD9, 0xDE), ApplicationTheme.Dark);

        _store = new ConfigStore();
        var firstRun = !File.Exists(_store.FilePath);
        _config = _store.Load();

        _runner = new ScenarioRunner();
        _runner.Progress += OnRunProgress;

        _hotkeys = new HotkeyManager();
        _hotkeys.HotkeyPressed += OnHotkeyPressed;

        _tray = new TrayService();
        _tray.OpenSettingsRequested += (_, _) => ShowSettings();
        _tray.ExitRequested += (_, _) => Shutdown();

        StartupManager.Apply(_config.RunAtStartup);
        ApplyHotkeys(announce: false);

        if (firstRun)
        {
            ShowSettings();
        }
    }

    private async void OnHotkeyPressed(object? sender, Guid scenarioId)
    {
        var scenario = _config.Scenarios.FirstOrDefault(item => item.Id == scenarioId);
        if (scenario is null)
        {
            return;
        }

        try
        {
            await _runner.RunAsync(scenario);
        }
        catch (Exception ex)
        {
            _tray.Notify("Haunt", "Ошибка: " + ex.Message);
        }
    }

    private void OnRunProgress(object? sender, RunProgressEventArgs e)
    {
        // Прогресс может прийти из пула потоков — в трей и в окно пишем только из UI-потока.
        Dispatcher.Invoke(() =>
        {
            _settingsWindow?.AppendLog(e.Message);
            _tray.SetTooltip(e.Message);

            if (_config.ShowNotifications && e.Status is RunStatus.Finished or RunStatus.Failed)
            {
                _tray.Notify("Haunt", e.Message);
            }
        });
    }

    private void ApplyHotkeys(bool announce)
    {
        _hotkeys.UnregisterAll();

        var problems = new List<string>();
        foreach (var scenario in _config.Scenarios.Where(item => item.Enabled))
        {
            if (!_hotkeys.TryRegister(scenario.Id, scenario.Hotkey, out var error))
            {
                problems.Add($"{scenario.Name}: {error}");
            }
        }

        _settingsWindow?.SetHotkeyProblems(problems);

        _tray.SetTooltip(problems.Count == 0
            ? "Haunt — комбинации активны"
            : "Haunt — часть комбинаций не назначена");

        if (announce && problems.Count > 0)
        {
            _tray.Notify("Комбинации не назначены", string.Join("; ", problems));
        }
    }

    private void ShowSettings()
    {
        if (_settingsWindow is not null)
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
            {
                _settingsWindow.WindowState = WindowState.Normal;
            }

            _settingsWindow.Activate();
            return;
        }

        var viewModel = new SettingsViewModel(_config, _store);

        viewModel.Saved += (_, _) =>
        {
            StartupManager.Apply(_config.RunAtStartup);
            ApplyHotkeys(announce: true);
        };

        viewModel.RunRequested += async (_, scenario) =>
        {
            _runner.ResetCursor(scenario.Id);
            await _runner.RunAsync(scenario);
        };

        _settingsWindow = new SettingsWindow { DataContext = viewModel };
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeys?.Dispose();
        _tray?.Dispose();
        _instanceMutex?.Dispose();
        base.OnExit(e);
    }
}
