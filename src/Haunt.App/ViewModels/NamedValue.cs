namespace Haunt.App.ViewModels;

/// <summary>Пара «значение + подпись» для выпадающих списков.</summary>
public sealed class NamedValue<T>
{
    public NamedValue(T value, string label)
    {
        Value = value;
        Label = label;
    }

    public T Value { get; }

    public string Label { get; }

    public override string ToString() => Label;
}
