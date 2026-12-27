namespace Haunt.Core.Models;

/// <summary>Один шаг сценария: что запустить и чего дождаться после запуска.</summary>
public sealed class LaunchStep
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "Новый шаг";

    public bool Enabled { get; set; } = true;

    public StepKind Kind { get; set; } = StepKind.Executable;

    /// <summary>Путь к файлу, адрес, AUMID или имя задачи — в зависимости от <see cref="Kind"/>.</summary>
    public string Target { get; set; } = string.Empty;

    public string Arguments { get; set; } = string.Empty;

    public string WorkingDirectory { get; set; } = string.Empty;

    /// <summary>Не запускать повторно, если процесс уже висит в памяти.</summary>
    public bool SkipIfRunning { get; set; } = true;

    /// <summary>Имя процесса для проверки. Пусто — возьмём из пути к файлу.</summary>
    public string ProcessNameForCheck { get; set; } = string.Empty;

    public ReadinessCheck Readiness { get; set; } = new();

    public LaunchStep Clone()
    {
        var copy = (LaunchStep)MemberwiseClone();
        copy.Id = Guid.NewGuid();
        copy.Readiness = Readiness.Clone();
        return copy;
    }
}
