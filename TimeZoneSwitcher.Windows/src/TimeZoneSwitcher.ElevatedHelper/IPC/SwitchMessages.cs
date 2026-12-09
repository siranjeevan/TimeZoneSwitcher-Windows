using System.IO.Pipes;
using System.Text.Json;

namespace TimeZoneSwitcher.ElevatedHelper.IPC;

public sealed record SwitchResponse(bool Success, string? ErrorCode, string? ErrorMessage, string? VerifiedWindowsId);

public static class PipeResponseWriter
{
    public static async Task SendAsync(string pipeName, SwitchResponse response)
    {
        using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.Out);
        await client.ConnectAsync(5000).ConfigureAwait(false);
        using var writer = new StreamWriter(client) { AutoFlush = true };
        var json = JsonSerializer.Serialize(response);
        await writer.WriteAsync(json).ConfigureAwait(false);
    }
}
