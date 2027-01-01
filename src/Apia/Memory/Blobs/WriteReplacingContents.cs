namespace Apia.Memory.Blobs;

/// <summary>Contents that write with the given function.</summary>
public sealed class WriteReplacingContents(IContents inner, Func<Guid, Stream, Task> write)
    : ContentsEnvelope(write, inner.Stream, inner.Remove);
