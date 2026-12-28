using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using Haunt.App.Interop;
using Haunt.App.ViewModels;
using Microsoft.Win32;

namespace Haunt.App.Views;

public partial class SettingsWindow : Window
{
    /// <summary>Сколько последних строк журнала держать в окне.</summary>
    private const int MaxLogLines = 300;

    public SettingsWindow()
    {
        InitializeComponent();

        // Без системной рамки развёрнутое окно закрыло бы панель задач — ограничиваем рабочей областью.
        MaxWidth = SystemParameters.WorkArea.Width;
        MaxHeight = SystemParameters.WorkArea.Height;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Прозрачное окно + размытие того, что под ним. Густоту тумана задаёт FogVeilBrush в теме.
        BlurBehind.Enable(new WindowInteropHelper(this).Handle);
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);

        var maximized = WindowState == WindowState.Maximized;
        MaximizeButton.Content = maximized ? "\uE923" : "\uE922";
        MaximizeButton.ToolTip = maximized ? "Восстановить" : "Развернуть";
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    // Закрытие окна не выходит из приложения: оно продолжает жить в трее.
    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    /// <summary>Дописывает строку в журнал внизу окна.</summary>
    public void AppendLog(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        LogBox.AppendText($"{DateTime.Now:HH:mm:ss}  {message}{Environment.NewLine}");

        // Пока окно открыто, журнал иначе рос бы бесконечно. LineCount равен -1, если поле ещё не размечено.
        var lines = LogBox.LineCount;
        if (lines > MaxLogLines)
        {
            var cut = LogBox.GetCharacterIndexFromLineIndex(lines - MaxLogLines);
            if (cut > 0)
            {
                LogBox.Text = LogBox.Text[cut..];
            }
        }

        LogBox.ScrollToEnd();
    }

    /// <summary>Показывает под полем комбинации, почему она не назначилась.</summary>
    public void SetHotkeyProblems(IReadOnlyCollection<string> problems)
    {
        if (DataContext is not SettingsViewModel viewModel)
        {
            return;
        }

        foreach (var scenario in viewModel.Scenarios)
        {
            scenario.HotkeyStatus = string.Empty;
        }

        foreach (var problem in problems)
        {
            var separator = problem.IndexOf(':');
            if (separator <= 0)
            {
                continue;
            }

            var name = problem[..separator];
            var reason = problem[(separator + 1)..].Trim();

            foreach (var scenario in viewModel.Scenarios)
            {
                if (string.Equals(scenario.Name, name, StringComparison.Ordinal))
                {
                    scenario.HotkeyStatus = reason;
                }
            }

            AppendLog(problem);
        }
    }

    private void OnBrowseClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel { SelectedStep: { } step })
        {
            return;
        }

        var dialog = new OpenFileDialog
        {
            Title = "Выбери программу",
            Filter = "Программы и ярлыки (*.exe;*.lnk;*.bat;*.cmd)|*.exe;*.lnk;*.bat;*.cmd|Все файлы (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) == true)
        {
            step.Target = dialog.FileName;

            if (string.IsNullOrWhiteSpace(step.Name) || step.Name == "Новый шаг")
            {
                step.Name = System.IO.Path.GetFileNameWithoutExtension(dialog.FileName);
            }
        }
    }

    private void OnClearLogClick(object sender, RoutedEventArgs e) => LogBox.Clear();
}
