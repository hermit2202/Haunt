using System;
using System.Runtime.InteropServices;

namespace Haunt.App.Interop;

/// <summary>
/// Обычное размытие под окном (blur-behind) — как в KDE или Hyprland.
/// В отличие от системного Acrylic Windows 11, оно не добавляет свою плотную тонировку:
/// густоту «тумана» полностью задаёт полупрозрачный фон в разметке.
/// </summary>
internal static class BlurBehind
{
    private const int AccentEnableBlurBehind = 3;
    private const int WcaAccentPolicy = 19;

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public int AccentState;
        public int AccentFlags;
        public uint GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

    public static bool Enable(IntPtr hwnd)
    {
        var accent = new AccentPolicy { AccentState = AccentEnableBlurBehind };
        var size = Marshal.SizeOf<AccentPolicy>();
        var pointer = Marshal.AllocHGlobal(size);

        try
        {
            Marshal.StructureToPtr(accent, pointer, false);

            var data = new WindowCompositionAttributeData
            {
                Attribute = WcaAccentPolicy,
                Data = pointer,
                SizeOfData = size
            };

            return SetWindowCompositionAttribute(hwnd, ref data) != 0;
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }
}
