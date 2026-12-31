namespace Apia.Memory.Blobs;

/// <summary>Upload that only takes parts of the right size and only completes with all of them.</summary>
/// <remarks>Otherwise it throws InvalidOperationException.</remarks>
public sealed class SizeVerifyingUpload(IUpload inner, AwaitedSize size)
    : UploadEnvelope(
        inner.Begin,
        (part, raw) =>
            inner.WritePart(
                part,
                new SizeVerifyingStream(raw, new PartSizes(size)[part])
            ),
        () =>
            inner.ArrivedParts()
                .Where(arrived => HasRightSize(arrived, new PartSizes(size))),
        async () =>
        {
            await VerifyParts(inner, new PartSizes(size));
            await inner.Complete();
        }
    )
{
    private static async Task VerifyParts(IUpload inner, PartSizes sizes)
    {
        var arrivedParts = await inner.ArrivedParts()
            .ToListAsync();
        var missingParts = Enumerable.Range(0, sizes.Count)
            .Except(
                arrivedParts.Where(arrived => HasRightSize(arrived, sizes))
                    .Select(arrived => arrived.Part)
            ).ToList();
        if (missingParts.Count > 0 || arrivedParts.Count > sizes.Count)
            throw new InvalidOperationException(
                $"The raw data awaits {sizes.Sum(bytes => (long)bytes)} bytes in {sizes.Count} parts, and "
                + $"{arrivedParts.Sum(arrived => arrived.Bytes)} bytes in {arrivedParts.Count} parts have arrived. "
                + $"Missing or of a wrong size: {string.Join(", ", missingParts.Take(10))}."
            );
    }

    private static bool HasRightSize(ArrivedPart arrived, PartSizes sizes) =>
        arrived.Part < sizes.Count && arrived.Bytes == sizes[arrived.Part];
}
