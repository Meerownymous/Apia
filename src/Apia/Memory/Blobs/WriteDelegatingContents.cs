namespace Apia.Memory.Blobs;

/// <summary>Contents that write with the given function.</summary>
public sealed class WriteDelegatingContents(IContents inner, Func<Guid, Stream, Task> write)
    : ContentsEnvelope(write, inner.RawData, inner.Remove);
