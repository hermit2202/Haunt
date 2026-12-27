namespace Haunt.Core.Services;

public enum RunStatus
{
    Started,
    Launched,
    Skipped,
    Waiting,
    WaitTimeout,
    Failed,
    Finished
}

public sealed class RunProgressEventArgs : EventArgs
{
    public required string ScenarioName { get; init; }

    public string? StepName { get; init; }

    public int StepIndex { get; init; }

    public int StepCount { get; init; }

    public RunStatus Status { get; init; }

    public string Message { get; init; } = string.Empty;
}
