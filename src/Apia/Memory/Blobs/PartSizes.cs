using System.Collections;

namespace Apia.Memory.Blobs;

/// <summary>Size of each part in bytes.</summary>
// They keep the limits of S3, so an upload fits every contents.
public sealed class PartSizes(AwaitedSize size) : IReadOnlyList<int>
{
    private const int SMALLEST_PART_BYTES = 5 * 1024 * 1024;
    private const int MOST_PARTS = 10_000;

    public int Count =>
        size is { Bytes: >= 0, PartBytes: > 0 }
            && (size.Bytes <= size.PartBytes || size.PartBytes >= SMALLEST_PART_BYTES)
            && size.Bytes <= (long)size.PartBytes * MOST_PARTS
            ? (int)((size.Bytes + size.PartBytes - 1) / size.PartBytes)
            : throw new ArgumentException(
                $"Raw data of {size.Bytes} bytes can't arrive in parts of {size.PartBytes} bytes. A part has at least "
                + $"{SMALLEST_PART_BYTES} bytes, except the last one, and there are {MOST_PARTS} parts at most."
            );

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
