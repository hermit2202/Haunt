using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Haunt.App.Services;
using Haunt.Core.Models;

namespace Haunt.App.Controls;

/// <summary>Поле «нажми комбинацию»: перехватывает нажатие и превращает его в <see cref="HotkeyDefinition"/>.</summary>
public sealed class HotkeyTextBox : TextBox
{
    public static readonly DependencyProperty HotkeyProperty = DependencyProperty.Register(
        nameof(Hotkey),
        typeof(HotkeyDefinition),
        typeof(HotkeyTextBox),
        new FrameworkPropertyMetadata(
            null,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            OnHotkeyChanged));

    private static readonly DependencyPropertyKey KeyPartsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(KeyParts),
        typeof(IReadOnlyList<string>),
        typeof(HotkeyTextBox),
        new PropertyMetadata(new ReadOnlyCollection<string>(new List<string>())));

    /// <summary>Клавиши комбинации по отдельности — шаблон рисует каждую как кейкап.</summary>
    public static readonly DependencyProperty KeyPartsProperty = KeyPartsPropertyKey.DependencyProperty;

    public HotkeyTextBox()
    {
        IsReadOnly = true;
        IsReadOnlyCaretVisible = false;
        Focusable = true;
        Cursor = Cursors.Hand;
        ToolTip = "Поставь курсор сюда и нажми комбинацию. Escape — очистить.";
        UpdateText();
    }

    public HotkeyDefinition? Hotkey
    {
        get => (HotkeyDefinition?)GetValue(HotkeyProperty);
        set => SetValue(HotkeyProperty, value);
    }

    public IReadOnlyList<string> KeyParts => (IReadOnlyList<string>)GetValue(KeyPartsProperty);

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        // Текст в шаблоне скрыт (вместо него кейкапы), поэтому фокус по клику ставим сами.
        Focus();
        e.Handled = true;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        e.Handled = true;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key is Key.ImeProcessed or Key.DeadCharProcessed or Key.None)
        {
            return;
        }

        // Сами модификаторы комбинацией не считаются — ждём «настоящую» клавишу.
        if (key is Key.LeftCtrl or Key.RightCtrl
            or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin)
        {
            return;
        }

        if (key == Key.Escape)
        {
            Hotkey = new HotkeyDefinition();
            return;
        }

        var modifiers = HotkeyModifiers.None;
        var pressed = Keyboard.Modifiers;

        if (pressed.HasFlag(ModifierKeys.Control))
        {
            modifiers |= HotkeyModifiers.Control;
        }

        if (pressed.HasFlag(ModifierKeys.Alt))
        {
            modifiers |= HotkeyModifiers.Alt;
        }

        if (pressed.HasFlag(ModifierKeys.Shift))
        {
            modifiers |= HotkeyModifiers.Shift;
        }

        if (pressed.HasFlag(ModifierKeys.Windows))
        {
            modifiers |= HotkeyModifiers.Win;
        }

        // Без модификатора глобальный хоткей перехватывал бы обычный ввод, поэтому
        // одиночные клавиши разрешаем только для F1-F24.
        var isFunctionKey = key is >= Key.F1 and <= Key.F24;
        if (modifiers == HotkeyModifiers.None && !isFunctionKey)
        {
            return;
        }

        Hotkey = new HotkeyDefinition
        {
            Modifiers = modifiers,
            VirtualKey = (uint)KeyInterop.VirtualKeyFromKey(key)
        };
    }

    private static void OnHotkeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is HotkeyTextBox box)
        {
            box.UpdateText();
        }
    }

    private void UpdateText()
    {
        Text = HotkeyFormatter.Format(Hotkey);
        SetValue(KeyPartsPropertyKey, HotkeyFormatter.Parts(Hotkey));
    }
}
