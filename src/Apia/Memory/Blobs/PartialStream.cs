using System.Runtime.CompilerServices;

namespace Apia.Memory.Blobs;

/// <summary>Raw data that begins at this byte and may end early, with the length of the whole.</summary>
/// <remarks>A byte outside the whole throws InvalidOperationException.</remarks>
public sealed class PartialStream(Stream inner, long from, long blobSizeBytes) : Stream
{
    private readonly StrongBox<long> position = new(from);

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => blobSizeBytes;

    public override long Position
    {
        get => position.Value;
        set => throw new NotSupportedException();
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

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

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellation = default)
    {
        var chunkBytes = await inner.ReadAsync(buffer, cancellation);
        position.Value += chunkBytes;
        return from >= 0 && position.Value <= blobSizeBytes
            ? chunkBytes
            : throw new InvalidOperationException(
                $"The piece reaches from byte {from} to byte {position.Value}, and the raw data has {blobSizeBytes} bytes."
            );
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            inner.Dispose();
        base.Dispose(disposing);
    }
}
