using System.Collections.Generic;
using System.Windows.Input;
using Haunt.Core.Models;

namespace Haunt.App.Services;

public static class HotkeyFormatter
{
    public static string Format(HotkeyDefinition? hotkey)
    {
        var parts = Parts(hotkey);
        return parts.Count == 0 ? "не задана" : string.Join(" + ", parts);
    }

    /// <summary>Клавиши комбинации по отдельности: ["Ctrl", "Alt", "Enter"]. Пустой список, если комбинации нет.</summary>
    public static List<string> Parts(HotkeyDefinition? hotkey)
    {
        var parts = new List<string>(5);
        if (hotkey is null || hotkey.IsEmpty)
        {
            return parts;
        }

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            parts.Add("Alt");
        }

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            parts.Add("Shift");
        }

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Win))
        {
            parts.Add("Win");
        }

        parts.Add(KeyName(hotkey.VirtualKey));
        return parts;
    }

    private static string KeyName(uint virtualKey)
    {
        var key = KeyInterop.KeyFromVirtualKey((int)virtualKey);

        // У некоторых клавиш в WPF два имени на одно значение (Return/Enter, Next/PageDown),
        // и ToString() выбирает неудобное. Цифры верхнего ряда называются D0–D9.
        return key switch
        {
            Key.None => $"VK{virtualKey}",
            Key.Return => "Enter",
            Key.PageDown => "PageDown",
            Key.PageUp => "PageUp",
            Key.Capital => "CapsLock",
            Key.Back => "Backspace",
            >= Key.D0 and <= Key.D9 => ((int)(key - Key.D0)).ToString(),
            >= Key.NumPad0 and <= Key.NumPad9 => "Num" + (int)(key - Key.NumPad0),
            _ => key.ToString()
        };
    }
}
