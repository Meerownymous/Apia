using System.Runtime.CompilerServices;

namespace Apia.Memory.Blobs;

/// <summary>Stream that throws InvalidOperationException if it ends early or goes on too long.</summary>
public sealed class SizeVerifyingStream(Stream inner, long expectedBytes) : Stream
{
    private readonly StrongBox<long> readBytes = new(0);

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => expectedBytes;

    public override long Position
    {
        get => readBytes.Value;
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
        readBytes.Value += chunkBytes;
        return readBytes.Value > expectedBytes || chunkBytes == 0 && buffer.Length > 0 && readBytes.Value < expectedBytes
            ? throw new InvalidOperationException(
                $"The part has to be {expectedBytes} bytes long, and {readBytes.Value} bytes have arrived."
            )
            : chunkBytes;
    }
}
