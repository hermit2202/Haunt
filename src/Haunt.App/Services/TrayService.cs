using System;
using System.IO;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace Haunt.App.Services;

/// <summary>Иконка в области уведомлений. Берём NotifyIcon из WinForms — он идёт в составе SDK, пакеты не нужны.</summary>
public sealed class TrayService : IDisposable
{
    private readonly WinForms.NotifyIcon _icon;
    private bool _disposed;

    public TrayService()
    {
        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("Настройки", null, (_, _) => OpenSettingsRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add("Выход", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));

        _icon = new WinForms.NotifyIcon
        {
            Icon = LoadIcon(),
            Visible = true,
            Text = "Haunt",
            ContextMenuStrip = menu
        };

        _icon.DoubleClick += (_, _) => OpenSettingsRequested?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? OpenSettingsRequested;

    public event EventHandler? ExitRequested;

    public void Notify(string title, string message)
    {
        if (_disposed)
        {
            return;
        }

        _icon.BalloonTipTitle = title;
        _icon.BalloonTipText = message;
        _icon.ShowBalloonTip(3000);
    }

    public void SetTooltip(string text)
    {
        if (_disposed)
        {
            return;
        }

        // Windows обрезает подсказку трея, длинный текст просто не покажется.
        _icon.Text = text.Length <= 63 ? text : text[..63];
    }

    private static Drawing.Icon LoadIcon()
    {
        try
        {
            var uri = new Uri("pack://application:,,,/Assets/app.ico", UriKind.Absolute);
            var resource = System.Windows.Application.GetResourceStream(uri);
            if (resource is not null)
            {
                using Stream stream = resource.Stream;
                return new Drawing.Icon(stream);
            }
        }
        catch (Exception)
        {
            // Падать из-за иконки незачем — ниже системная запасная.
        }

        return Drawing.SystemIcons.Application;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _icon.Visible = false;
        _icon.Dispose();
    }
}
