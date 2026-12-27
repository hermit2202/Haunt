namespace Haunt.Core.Models;

/// <summary>Сценарий: комбинация клавиш и привязанный к ней список шагов.</summary>
public sealed class Scenario
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "Новый сценарий";

    public bool Enabled { get; set; } = true;

    public ScenarioMode Mode { get; set; } = ScenarioMode.RunAll;

    /// <summary>Через сколько секунд простоя счётчик шагов в режиме StepByStep сбрасывается на начало. 0 — не сбрасывать.</summary>
    public int StepByStepResetSeconds { get; set; } = 60;

    public HotkeyDefinition Hotkey { get; set; } = new();

    public List<LaunchStep> Steps { get; set; } = [];
}
