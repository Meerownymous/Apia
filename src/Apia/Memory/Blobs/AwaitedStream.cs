using System.Collections;

namespace Apia.Memory.Blobs;

/// <summary>Stream of raw data that arrives later, in parts of these sizes.</summary>
/// <remarks>Reading it throws InvalidOperationException.</remarks>
public sealed class AwaitedStream(IReadOnlyList<int> partSizes) : Stream, IEnumerable<int>
{
    public override bool CanRead => false;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => partSizes.Sum(bytes => (long)bytes);

    public override long Position
    {
        get => 0;
        set => throw new NotSupportedException();
    }

    public IEnumerator<int> GetEnumerator() => partSizes.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override void Flush()
    {
    }

    public override int Read(byte[] buffer, int offset, int count) =>
        throw new InvalidOperationException("The raw data is still awaited. Write its parts first.");

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
