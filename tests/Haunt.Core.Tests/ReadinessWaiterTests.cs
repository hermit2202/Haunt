using System.Net;
using System.Net.Sockets;
using Haunt.Core.Models;
using Haunt.Core.Services;
using Xunit;

namespace Haunt.Core.Tests;

public sealed class ReadinessWaiterTests
{
    [Fact]
    public async Task Waits_until_a_listening_port_answers()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        try
        {
            var ready = await new ReadinessWaiter().WaitAsync(
                new ReadinessCheck
                {
                    Kind = ReadinessKind.TcpPort,
                    Host = "127.0.0.1",
                    Port = port,
                    TimeoutMs = 3000
                },
                CancellationToken.None);

            Assert.True(ready);
        }
        finally
        {
            listener.Stop();
        }
    }

    [Fact]
    public async Task Gives_up_when_the_port_never_opens()
    {
        // Порт выбираем занятым-и-сразу-закрытым, чтобы на нём гарантированно никто не слушал.
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();

        var ready = await new ReadinessWaiter().WaitAsync(
            new ReadinessCheck
            {
                Kind = ReadinessKind.TcpPort,
                Host = "127.0.0.1",
                Port = port,
                TimeoutMs = 1000,
                PollIntervalMs = 100
            },
            CancellationToken.None);

        Assert.False(ready);
    }

    [Fact]
    public async Task Delay_mode_simply_waits()
    {
        var started = DateTime.UtcNow;

        var ready = await new ReadinessWaiter().WaitAsync(
            new ReadinessCheck { Kind = ReadinessKind.Delay, DelayMs = 150 },
            CancellationToken.None);

        Assert.True(ready);
        Assert.True((DateTime.UtcNow - started).TotalMilliseconds >= 100);
    }
}
