namespace Haunt.Core.Models;

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Win = 8
}

/// <summary>Глобальная комбинация клавиш: модификаторы + виртуальный код клавиши.</summary>
public sealed class HotkeyDefinition
{
    public HotkeyModifiers Modifiers { get; set; } = HotkeyModifiers.None;

    /// <summary>Virtual-key code — то, что ждёт RegisterHotKey.</summary>
    public uint VirtualKey { get; set; }

    public bool IsEmpty => VirtualKey == 0;

    public HotkeyDefinition Clone() => (HotkeyDefinition)MemberwiseClone();

    public bool SameAs(HotkeyDefinition? other)
        => other is not null && other.Modifiers == Modifiers && other.VirtualKey == VirtualKey;
}
