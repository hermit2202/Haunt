using Haunt.Core.Models;
using Haunt.Core.Services;
using Xunit;

namespace Haunt.Core.Tests;

public sealed class ConfigStoreTests
{
    [Fact]
    public void Save_then_load_returns_the_same_config()
    {
        var path = Path.Combine(Path.GetTempPath(), $"hkl-{Guid.NewGuid():N}.json");
        var store = new ConfigStore(path);

        var config = new AppConfig
        {
            RunAtStartup = true,
            Scenarios =
            [
                new Scenario
                {
                    Name = "Утро",
                    Mode = ScenarioMode.StepByStep,
                    Hotkey = new HotkeyDefinition
                    {
                        Modifiers = HotkeyModifiers.Control | HotkeyModifiers.Alt,
                        VirtualKey = 0x0D
                    },
                    Steps =
                    [
                        new LaunchStep
                        {
                            Name = "Прокси",
                            Kind = StepKind.Executable,
                            Target = @"C:\proxy\proxy.exe",
                            Readiness = new ReadinessCheck { Kind = ReadinessKind.TcpPort, Port = 1080 }
                        }
                    ]
                }
            ]
        };

        try
        {
            store.Save(config);
            var loaded = store.Load();

            Assert.True(loaded.RunAtStartup);
            var scenario = Assert.Single(loaded.Scenarios);
            Assert.Equal("Утро", scenario.Name);
            Assert.Equal(ScenarioMode.StepByStep, scenario.Mode);
            Assert.Equal(HotkeyModifiers.Control | HotkeyModifiers.Alt, scenario.Hotkey.Modifiers);
            Assert.Equal(0x0Du, scenario.Hotkey.VirtualKey);

            var step = Assert.Single(scenario.Steps);
            Assert.Equal(ReadinessKind.TcpPort, step.Readiness.Kind);
            Assert.Equal(1080, step.Readiness.Port);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Legacy_config_is_copied_once_when_the_new_one_is_missing()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"hkl-{Guid.NewGuid():N}");
        var legacy = Path.Combine(folder, "old", "config.json");
        var current = Path.Combine(folder, "new", "config.json");
        Directory.CreateDirectory(Path.GetDirectoryName(legacy)!);

        try
        {
            new ConfigStore(legacy, null).Save(new AppConfig { Scenarios = [new Scenario { Name = "Старый" }] });

            var loaded = new ConfigStore(current, legacy).Load();

            Assert.Equal("Старый", Assert.Single(loaded.Scenarios).Name);
            Assert.True(File.Exists(legacy));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Broken_file_falls_back_to_defaults_and_is_kept_aside()
    {
        var path = Path.Combine(Path.GetTempPath(), $"hkl-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, "{ это не json");

        try
        {
            var loaded = new ConfigStore(path).Load();

            Assert.NotEmpty(loaded.Scenarios);
            Assert.True(File.Exists(path + ".broken"));
        }
        finally
        {
            File.Delete(path + ".broken");
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
