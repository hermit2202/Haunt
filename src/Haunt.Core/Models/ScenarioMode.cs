namespace Haunt.Core.Models;

/// <summary>Что делает одно нажатие комбинации.</summary>
public enum ScenarioMode
{
    /// <summary>Запустить весь список разом, дожидаясь готовности каждого шага.</summary>
    RunAll,

    /// <summary>Запускать по одному шагу за нажатие.</summary>
    StepByStep
}
