using System.Net.Sockets;
using System.Text;

namespace FitnessCenterManagement.Services;

/// <summary>Reads newline-delimited UTF-8 messages without assuming TCP read boundaries.</summary>
public sealed class NetworkStreamLineReader : IDisposable
{
    private const int MaximumMessageBytes = 1024 * 1024;
    private readonly NetworkStream _stream;
    private readonly byte[] _buffer = new byte[4096];
    private readonly MemoryStream _currentLine = new();
    private int _offset;
    private int _available;

    public NetworkStreamLineReader(NetworkStream stream) => _stream = stream;

    public async Task<string?> ReadLineAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            if (_offset >= _available)
            {
                _available = await _stream.ReadAsync(_buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
                _offset = 0;
                if (_available == 0)
                {
                    if (_currentLine.Length == 0) return null;
                    return FinishLine();
                }
            }

            byte value = _buffer[_offset++];
            if (value == (byte)'\n') return FinishLine();
            if (_currentLine.Length >= MaximumMessageBytes)
                throw new InvalidDataException("The network message exceeded the 1 MB limit.");
            _currentLine.WriteByte(value);
        }
    }

    private string FinishLine()
    {
        byte[] bytes = _currentLine.ToArray();
        _currentLine.SetLength(0);
        int length = bytes.Length > 0 && bytes[^1] == (byte)'\r' ? bytes.Length - 1 : bytes.Length;
        return new UTF8Encoding(false, true).GetString(bytes, 0, length);
    }

    public void Dispose() => _currentLine.Dispose();
}

public static class NetworkStreamProtocol
{
    public static async Task WriteLineAsync(NetworkStream stream, string message, CancellationToken cancellationToken)
    {
        byte[] payload = Encoding.UTF8.GetBytes(message + "\n");
        await stream.WriteAsync(payload.AsMemory(), cancellationToken).ConfigureAwait(false);
        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }
}
