namespace Apia.Memory.Blobs;

/// <summary>Raw data of a blob that arrives later, in parts.</summary>
// Saving the blob begins the upload.
public sealed class AwaitedContent(long sizeBytes, int partBytes)
    : ContentEnvelope(() =>
        Task.FromResult<Stream>(
            new AwaitedStream(
                new PartSizes(new AwaitedSize(sizeBytes, partBytes))
            )
        )
    );
