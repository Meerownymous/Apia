namespace Apia.Memory.Blobs;

/// <summary>Contents that write with the given functions.</summary>
public sealed class WriteDelegatingContents(
    IContents inner, Func<Guid, Stream, Task> write, Func<Guid, Stream, long, long, Task> writePiece
)
    : ContentsEnvelope(write, writePiece, inner.RawData, inner.Remove);
