using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using Haunt.Core.Models;

namespace Haunt.App.Interop;

/// <summary>
/// Регистрирует глобальные комбинации через RegisterHotKey и ловит WM_HOTKEY
/// в скрытом message-only окне. Клавиатура при этом не опрашивается вообще:
/// система сама присылает сообщение, поэтому в простое приложение не тратит процессор.
/// </summary>
public sealed class HotkeyManager : IDisposable
{
    private readonly HwndSource _source;
    private readonly Dictionary<int, Guid> _registered = new();
    private int _nextId = 0x5A00;
    private bool _disposed;

    public HotkeyManager()
    {
        var parameters = new HwndSourceParameters("Haunt.MessageWindow")
        {
            ParentWindow = NativeMethods.HwndMessage,
            WindowStyle = 0,
            PositionX = 0,
            PositionY = 0,
            Width = 0,
            Height = 0
        };

        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
    }

    public event EventHandler<Guid>? HotkeyPressed;

    public bool TryRegister(Guid scenarioId, HotkeyDefinition? hotkey, out string error)
    {
        error = string.Empty;

        if (hotkey is null || hotkey.IsEmpty)
        {
            error = "комбинация не задана";
            return false;
        }

        var id = _nextId++;
        var modifiers = ToNative(hotkey.Modifiers) | NativeMethods.ModNoRepeat;

        if (!NativeMethods.RegisterHotKey(_source.Handle, id, modifiers, hotkey.VirtualKey))
        {
            var code = Marshal.GetLastWin32Error();
            error = code == NativeMethods.ErrorHotkeyAlreadyRegistered
                ? "комбинация уже занята другой программой"
                : $"не удалось зарегистрировать (код {code})";
            return false;
        }

        _registered[id] = scenarioId;
        return true;
    }

    public void UnregisterAll()
    {
        foreach (var id in _registered.Keys)
        {
            NativeMethods.UnregisterHotKey(_source.Handle, id);
        }

        _registered.Clear();
    }

    private static uint ToNative(HotkeyModifiers modifiers)
    {
        uint result = 0;

        if (modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            result |= NativeMethods.ModAlt;
        }

        if (modifiers.HasFlag(HotkeyModifiers.Control))
        {
            result |= NativeMethods.ModControl;
        }

        if (modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            result |= NativeMethods.ModShift;
        }

        if (modifiers.HasFlag(HotkeyModifiers.Win))
        {
            result |= NativeMethods.ModWin;
        }

        return result;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != NativeMethods.WmHotkey)
        {
            return IntPtr.Zero;
        }

        if (_registered.TryGetValue(wParam.ToInt32(), out var scenarioId))
        {
            handled = true;
            HotkeyPressed?.Invoke(this, scenarioId);
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        UnregisterAll();
        _source.RemoveHook(WndProc);
        _source.Dispose();
    }
}
