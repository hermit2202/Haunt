namespace Haunt.Core.Models;

/// <summary>Весь конфиг приложения — то, что лежит в config.json.</summary>
public sealed class AppConfig
{
    public int Version { get; set; } = 1;

    public bool RunAtStartup { get; set; }

    public bool ShowNotifications { get; set; } = true;

    /// <summary>Густота «тумана» поверх размытия окна: 0 — полностью прозрачно, 1 — сплошной фон.</summary>
    public double FogOpacity { get; set; } = 0.55;

    public List<Scenario> Scenarios { get; set; } = [];

    /// <summary>Конфиг при первом запуске: заготовка утреннего сценария, которую остаётся дописать под себя.</summary>
    public static AppConfig CreateDefault()
    {
        var scenario = new Scenario
        {
            Name = "Утро",
            Mode = ScenarioMode.RunAll,
            Hotkey = new HotkeyDefinition
            {
                Modifiers = HotkeyModifiers.Control | HotkeyModifiers.Alt,
                VirtualKey = 0x0D // Enter
            },
            Steps =
            [
                new LaunchStep
                {
                    Name = "VPN",
                    Kind = StepKind.Executable,
                    Target = string.Empty,
                    Readiness = new ReadinessCheck
                    {
                        Kind = ReadinessKind.HttpOk,
                        Url = "https://github.com",
                        TimeoutMs = 40000
                    }
                },
                new LaunchStep
                {
                    Name = "Прокси для Telegram",
                    Kind = StepKind.Executable,
                    Target = string.Empty,
                    Readiness = new ReadinessCheck
                    {
                        Kind = ReadinessKind.TcpPort,
                        Host = "127.0.0.1",
                        Port = 1080,
                        TimeoutMs = 20000
                    }
                },
                new LaunchStep
                {
                    Name = "Telegram",
                    Kind = StepKind.StoreApp,
                    Target = string.Empty
                },
                new LaunchStep
                {
                    Name = "Rider",
                    Kind = StepKind.Executable,
                    Target = string.Empty
                },
                new LaunchStep
                {
                    Name = "GitHub",
                    Kind = StepKind.Url,
                    Target = "https://github.com",
                    SkipIfRunning = false
                }
            ]
        };

        return new AppConfig { Scenarios = [scenario] };
    }
}
