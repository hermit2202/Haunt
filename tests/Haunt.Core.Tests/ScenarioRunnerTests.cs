using Haunt.Core.Models;
using Haunt.Core.Services;
using Xunit;

namespace Haunt.Core.Tests;

public sealed class ScenarioRunnerTests
{
    [Fact]
    public async Task RunAll_launches_every_enabled_step_in_order()
    {
        var launcher = new FakeLauncher();
        var runner = new ScenarioRunner(launcher, new NoWait(), new NothingRunning());

        var scenario = Build(ScenarioMode.RunAll);
        scenario.Steps[1].Enabled = false;

        await runner.RunAsync(scenario);

        Assert.Equal(new[] { "Первый", "Третий" }, launcher.Launched);
    }

    [Fact]
    public async Task StepByStep_moves_one_step_per_press_and_wraps_around()
    {
        var launcher = new FakeLauncher();
        var runner = new ScenarioRunner(launcher, new NoWait(), new NothingRunning());

        var scenario = Build(ScenarioMode.StepByStep);

        await runner.RunAsync(scenario);
        await runner.RunAsync(scenario);
        await runner.RunAsync(scenario);
        await runner.RunAsync(scenario);

        Assert.Equal(new[] { "Первый", "Второй", "Третий", "Первый" }, launcher.Launched);
    }

    [Fact]
    public async Task Running_programs_are_not_started_twice()
    {
        var launcher = new FakeLauncher();
        var runner = new ScenarioRunner(launcher, new NoWait(), new AlreadyRunning("Второй"));

        var scenario = Build(ScenarioMode.RunAll);
        foreach (var step in scenario.Steps)
        {
            step.SkipIfRunning = true;
            step.ProcessNameForCheck = step.Name;
        }

        await runner.RunAsync(scenario);

        Assert.Equal(new[] { "Первый", "Третий" }, launcher.Launched);
    }

    private static Scenario Build(ScenarioMode mode) => new()
    {
        Name = "Тест",
        Mode = mode,
        StepByStepResetSeconds = 0,
        Steps =
        [
            new LaunchStep { Name = "Первый", Target = "a.exe", SkipIfRunning = false },
            new LaunchStep { Name = "Второй", Target = "b.exe", SkipIfRunning = false },
            new LaunchStep { Name = "Третий", Target = "c.exe", SkipIfRunning = false }
        ]
    };

    private sealed class FakeLauncher : IStepLauncher
    {
        public List<string> Launched { get; } = [];

        public void Launch(LaunchStep step) => Launched.Add(step.Name);
    }

    private sealed class NoWait : IReadinessWaiter
    {
        public Task<bool> WaitAsync(ReadinessCheck check, CancellationToken cancellationToken) => Task.FromResult(true);
    }

    private sealed class NothingRunning : IProcessProbe
    {
        public bool IsRunning(string processName) => false;
    }

    private sealed class AlreadyRunning : IProcessProbe
    {
        private readonly string _name;

        public AlreadyRunning(string name) => _name = name;

        public bool IsRunning(string processName) => processName == _name;
    }
}
