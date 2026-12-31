using System.Runtime.CompilerServices;

namespace Apia.Memory.Blobs;

/// <summary>Raw data as a stream you can seek in, read from a stream that starts at the position.</summary>
// It opens the next stream after a seek, and whenever the current one ends before the raw data does.
public sealed class ReopeningStream(long length, Stream first, Func<long, Task<Stream>> positionAsStream) : Stream
{
    private readonly StrongBox<long> position = new(0);
    private readonly OpenedStream[] opened = [new OpenedStream(first, 0)];

    public override bool CanRead => true;

    public override bool CanSeek => true;

    public override bool CanWrite => false;

    public override long Length => length;

    public override long Position
    {
        get => position.Value;
        set => position.Value = value;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        position.Value = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => position.Value + offset,
            _ => length + offset
        };
        return position.Value;
    }

    public override int Read(byte[] buffer, int offset, int count) =>
        ReadAsync(
            buffer.AsMemory(offset, count)
        ).AsTask()
            .GetAwaiter()
            .GetResult();

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellation) =>
        ReadAsync(
            buffer.AsMemory(offset, count),
            cancellation
        ).AsTask();

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellation = default) =>
        position.Value < length && buffer.Length > 0
            ? await ReadOrReopen(buffer, cancellation)
            : 0;

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            opened[0]
                .Raw
                .Dispose();
        base.Dispose(disposing);
    }

    private async Task<int> ReadOrReopen(Memory<byte> buffer, CancellationToken cancellation)
    {
        if (opened[0].Position != position.Value)
            await Reopen();
        var readBytes = await ReadOn(buffer, cancellation);
        if (readBytes == 0)
        {
            await Reopen();
            readBytes = await ReadOn(buffer, cancellation);
        }
        return readBytes > 0
            ? readBytes
            : throw new EndOfStreamException($"The raw data ends at {position.Value} of {length} bytes.");
    }

    private async Task Reopen()
    {
        await opened[0]
            .Raw
            .DisposeAsync();
        opened[0] = new OpenedStream(
            await positionAsStream(position.Value),
            position.Value
        );
    }

    private async Task<int> ReadOn(Memory<byte> buffer, CancellationToken cancellation)
    {
        var readBytes = await opened[0]
            .Raw
            .ReadAsync(buffer, cancellation);
        position.Value += readBytes;
        opened[0] = opened[0] with { Position = position.Value };
        return readBytes;
    }

    /// <summary>Stream, and the position in the raw data where its next byte lies.</summary>
    private sealed record OpenedStream(Stream Raw, long Position);
}
