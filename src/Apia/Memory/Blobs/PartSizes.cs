using System.Collections;

namespace Apia.Memory.Blobs;

/// <summary>Size of each part in bytes.</summary>
public sealed class PartSizes(AwaitedSize size) : IReadOnlyList<int>
{
    public int Count =>
        size is { Bytes: >= 0, PartBytes: > 0 }
            ? checked((int)((size.Bytes + size.PartBytes - 1) / size.PartBytes))
            : throw new ArgumentException($"Raw data of {size.Bytes} bytes can't arrive in parts of {size.PartBytes} bytes.");

    public int this[int part] =>
        part >= 0 && part < Count
            ? (int)Math.Min(size.PartBytes, size.Bytes - (long)part * size.PartBytes)
            : throw new ArgumentOutOfRangeException(nameof(part), part, $"The raw data has {Count} parts, counted from 0.");

    public IEnumerator<int> GetEnumerator() =>
        Enumerable.Range(0, Count)
            .Select(part => this[part])
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
