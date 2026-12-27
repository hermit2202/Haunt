using System.Net.Http;
using System.Net.Sockets;
using Haunt.Core.Models;

namespace Haunt.Core.Services;

public interface IReadinessWaiter
{
    Task<bool> WaitAsync(ReadinessCheck check, CancellationToken cancellationToken);
}

/// <summary>
/// Ждёт, пока шаг реально станет готов: отзовётся порт, появится процесс, ответит сервер.
/// Это главное отличие от «подождать 5 секунд и надеяться».
/// </summary>
public sealed class ReadinessWaiter : IReadinessWaiter
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };

    public async Task<bool> WaitAsync(ReadinessCheck check, CancellationToken cancellationToken)
    {
        if (check is null || check.Kind == ReadinessKind.None)
        {
            return true;
        }

        if (check.Kind == ReadinessKind.Delay)
        {
            await Task.Delay(Math.Clamp(check.DelayMs, 0, 600000), cancellationToken).ConfigureAwait(false);
            return true;
        }

        var timeout = Math.Clamp(check.TimeoutMs, 1000, 600000);
        var poll = Math.Clamp(check.PollIntervalMs, 100, 10000);
        var deadline = DateTime.UtcNow.AddMilliseconds(timeout);

        while (!cancellationToken.IsCancellationRequested)
        {
            if (await IsReadyAsync(check, cancellationToken).ConfigureAwait(false))
            {
                return true;
            }

            if (DateTime.UtcNow >= deadline)
            {
                return false;
            }

            await Task.Delay(poll, cancellationToken).ConfigureAwait(false);
        }

        return false;
    }

    private static async Task<bool> IsReadyAsync(ReadinessCheck check, CancellationToken cancellationToken)
    {
        try
        {
            switch (check.Kind)
            {
                case ReadinessKind.TcpPort:
                    return await IsPortOpenAsync(check, cancellationToken).ConfigureAwait(false);

                case ReadinessKind.Process:
                    return ProcessHelper.IsRunning(check.ProcessName);

                case ReadinessKind.HttpOk:
                    if (string.IsNullOrWhiteSpace(check.Url))
                    {
                        return false;
                    }

                    using (var response = await Http
                               .GetAsync(check.Url, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                               .ConfigureAwait(false))
                    {
                        return response.IsSuccessStatusCode;
                    }

                default:
                    return true;
            }
        }
        catch (Exception)
        {
            // Любая ошибка проверки значит «ещё не готово» — пробуем снова на следующей итерации.
            return false;
        }
    }

    private static async Task<bool> IsPortOpenAsync(ReadinessCheck check, CancellationToken cancellationToken)
    {
        if (check.Port is <= 0 or > 65535)
        {
            return false;
        }

        var host = string.IsNullOrWhiteSpace(check.Host) ? "127.0.0.1" : check.Host.Trim();

        using var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        attempt.CancelAfter(TimeSpan.FromSeconds(2));

        using var client = new TcpClient();
        await client.ConnectAsync(host, check.Port, attempt.Token).ConfigureAwait(false);
        return client.Connected;
    }
}
