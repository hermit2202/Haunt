using System;
using System.Runtime.InteropServices;

namespace Haunt.App.Interop;

internal static class NativeMethods
{
    public const int WmHotkey = 0x0312;

    public const uint ModAlt = 0x0001;
    public const uint ModControl = 0x0002;
    public const uint ModShift = 0x0004;
    public const uint ModWin = 0x0008;

    /// <summary>Без автоповтора: зажатая комбинация не должна срабатывать десять раз в секунду.</summary>
    public const uint ModNoRepeat = 0x4000;

    /// <summary>ERROR_HOTKEY_ALREADY_REGISTERED.</summary>
    public const int ErrorHotkeyAlreadyRegistered = 1409;

    /// <summary>HWND_MESSAGE — окно без интерфейса, только для приёма сообщений.</summary>
    public static readonly IntPtr HwndMessage = new(-3);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    /// <summary>DWMWA_USE_IMMERSIVE_DARK_MODE — тёмный заголовок окна (Windows 10 20H1+ и 11).</summary>
    public const int DwmwaUseImmersiveDarkMode = 20;

    /// <summary>DWMWA_BORDER_COLOR — цвет рамки окна (Windows 11).</summary>
    public const int DwmwaBorderColor = 34;

    /// <summary>DWMWA_CAPTION_COLOR — цвет заголовка окна (Windows 11).</summary>
    public const int DwmwaCaptionColor = 35;

    /// <summary>DWMWA_SYSTEMBACKDROP_TYPE — системный фон окна (Mica/Acrylic), Windows 11 22H2+.</summary>
    public const int DwmwaSystemBackdropType = 38;

    [DllImport("dwmapi.dll")]
    public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
