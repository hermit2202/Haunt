using Haunt.Core.Models;

namespace Haunt.Core.Services;

/// <summary>Выполняет сценарий: либо весь список сразу, либо по шагу за нажатие.</summary>
public sealed class ScenarioRunner
{
    private readonly IStepLauncher _launcher;
    private readonly IReadinessWaiter _waiter;
    private readonly IProcessProbe _probe;

    private readonly Dictionary<Guid, int> _cursor = new();
    private readonly Dictionary<Guid, DateTime> _lastPress = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _cursorSync = new();

    public ScenarioRunner(
        IStepLauncher? launcher = null,
        IReadinessWaiter? waiter = null,
        IProcessProbe? probe = null)
    {
        _launcher = launcher ?? new ProcessStepLauncher();
        _waiter = waiter ?? new ReadinessWaiter();
        _probe = probe ?? new ProcessProbe();
    }

    public event EventHandler<RunProgressEventArgs>? Progress;

    /// <summary>Сбросить счётчик шагов для режима «по одному за нажатие».</summary>
    public void ResetCursor(Guid scenarioId)
    {
        lock (_cursorSync)
        {
            _cursor.Remove(scenarioId);
            _lastPress.Remove(scenarioId);
        }
    }

    public async Task RunAsync(Scenario scenario, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scenario);

        // Повторное нажатие во время работы игнорируем, иначе наплодим копий.
        if (!await _gate.WaitAsync(0, cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        try
        {
            if (scenario.Mode == ScenarioMode.StepByStep)
            {
                RunNextStep(scenario);
            }
            else
            {
                await RunAllAsync(scenario, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task RunAllAsync(Scenario scenario, CancellationToken cancellationToken)
    {
        var steps = scenario.Steps.Where(step => step.Enabled).ToList();
        Report(scenario, null, 0, steps.Count, RunStatus.Started, $"Запуск: {scenario.Name}");

        for (var index = 0; index < steps.Count; index++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            var step = steps[index];
            var position = index + 1;

            if (IsAlreadyRunning(step))
            {
                Report(scenario, step.Name, position, steps.Count, RunStatus.Skipped, $"{step.Name}: уже запущено");
                continue;
            }

            try
            {
                _launcher.Launch(step);
                Report(scenario, step.Name, position, steps.Count, RunStatus.Launched, $"{step.Name}: запущено");
            }
            catch (Exception ex)
            {
                Report(scenario, step.Name, position, steps.Count, RunStatus.Failed, $"{step.Name}: ошибка — {ex.Message}");
                continue;
            }

            if (step.Readiness.Kind == ReadinessKind.None)
            {
                continue;
            }

            Report(scenario, step.Name, position, steps.Count, RunStatus.Waiting, $"{step.Name}: ожидание готовности");

            bool ready;
            try
            {
                ready = await _waiter.WaitAsync(step.Readiness, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (!ready)
            {
                Report(scenario, step.Name, position, steps.Count, RunStatus.WaitTimeout,
                    $"{step.Name}: готовность не подтверждена, идём дальше");
            }
        }

        Report(scenario, null, steps.Count, steps.Count, RunStatus.Finished, $"Готово: {scenario.Name}");
    }

    private void RunNextStep(Scenario scenario)
    {
        var steps = scenario.Steps.Where(step => step.Enabled).ToList();
        if (steps.Count == 0)
        {
            Report(scenario, null, 0, 0, RunStatus.Finished, $"{scenario.Name}: нет включённых шагов");
            return;
        }

        int index;
        lock (_cursorSync)
        {
            var now = DateTime.UtcNow;
            if (scenario.StepByStepResetSeconds > 0
                && _lastPress.TryGetValue(scenario.Id, out var last)
                && (now - last).TotalSeconds > scenario.StepByStepResetSeconds)
            {
                _cursor[scenario.Id] = 0;
            }

            _lastPress[scenario.Id] = now;

            index = _cursor.GetValueOrDefault(scenario.Id);
            if (index < 0 || index >= steps.Count)
            {
                index = 0;
            }

            _cursor[scenario.Id] = (index + 1) % steps.Count;
        }

        var step = steps[index];
        var position = index + 1;

        try
        {
            _launcher.Launch(step);
            Report(scenario, step.Name, position, steps.Count, RunStatus.Launched,
                $"{position}/{steps.Count} — {step.Name}");
        }
        catch (Exception ex)
        {
            Report(scenario, step.Name, position, steps.Count, RunStatus.Failed, $"{step.Name}: ошибка — {ex.Message}");
        }
    }

    private bool IsAlreadyRunning(LaunchStep step)
    {
        if (!step.SkipIfRunning)
        {
            return false;
        }

        var name = string.IsNullOrWhiteSpace(step.ProcessNameForCheck)
            ? ProcessHelper.GuessProcessName(step)
            : step.ProcessNameForCheck;

        return !string.IsNullOrWhiteSpace(name) && _probe.IsRunning(name);
    }

    private void Report(Scenario scenario, string? stepName, int index, int count, RunStatus status, string message)
    {
        Progress?.Invoke(this, new RunProgressEventArgs
        {
            ScenarioName = scenario.Name,
            StepName = stepName,
            StepIndex = index,
            StepCount = count,
            Status = status,
            Message = message
        });
    }
}
