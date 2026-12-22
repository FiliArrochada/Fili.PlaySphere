using System.Net.Sockets;
using System.Text;

namespace Fili.PlaySphere.Streaming;

/// <summary>An RTSP response: status line, headers (case-insensitive) and body.</summary>
public sealed record RtspResponse(int Status, IReadOnlyDictionary<string, string> Headers, string Body)
{
    public string? Header(string name) => Headers.TryGetValue(name, out var value) ? value : null;
}

/// <summary>
/// The host's RTSP dialect: plain text over TCP, one request per connection, the response ending
/// when the host closes it. CSeq is the first header, and a body's length is written exactly as
/// <c>Content-length: n</c>, the last header, since some hosts search for that spelling.
/// </summary>
public sealed class RtspClient(string connectAddress, int port, string urlHost)
{
    private int _cseq;

    public string? Session { get; private set; }

    public async Task<RtspResponse> SendAsync(string method, string target, string? body = null,
        IEnumerable<(string Name, string Value)>? headers = null, CancellationToken cancel = default)
    {
        var request = new StringBuilder();
        request.Append($"{method} {target} RTSP/1.0\r\n");
        request.Append($"CSeq: {++_cseq}\r\n");
        request.Append("X-GS-ClientVersion: 14\r\n");
        request.Append($"Host: {urlHost}\r\n");
        if (Session is not null)
            request.Append($"Session: {Session}\r\n");
        foreach (var (name, value) in headers ?? [])
            request.Append($"{name}: {value}\r\n");
        var bodyBytes = body is null ? [] : Encoding.ASCII.GetBytes(body);
        if (body is not null)
        {
            request.Append("Content-type: application/sdp\r\n");
            request.Append($"Content-length: {bodyBytes.Length}\r\n");
        }
        request.Append("\r\n");

        using var tcp = new TcpClient();
        await tcp.ConnectAsync(connectAddress, port, cancel);
        var stream = tcp.GetStream();
        var bytes = Encoding.ASCII.GetBytes(request.ToString()).Concat(bodyBytes).ToArray();
        await stream.WriteAsync(bytes, cancel); // one write: some hosts read a single packet
        using var reply = new MemoryStream();
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel))
        {
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            await stream.CopyToAsync(reply, timeout.Token);
        }
        var response = Parse(Encoding.ASCII.GetString(reply.ToArray()));
        if (response.Header("Session") is { } session)
            Session = session.Split(';')[0].Trim();
        return response;
    }

    internal static RtspResponse Parse(string text)
    {
        var split = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        var head = split < 0 ? text : text[..split];
        var body = split < 0 ? "" : text[(split + 4)..];
        var lines = head.Split("\r\n");
        var status = lines[0].Split(' ') is { Length: > 1 } parts && int.TryParse(parts[1], out var code) ? code : 0;
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines.Skip(1))
        {
            var colon = line.IndexOf(':');
            if (colon > 0)
                headers[line[..colon].Trim()] = line[(colon + 1)..].Trim();
        }
        return new RtspResponse(status, headers, body);
    }
}
