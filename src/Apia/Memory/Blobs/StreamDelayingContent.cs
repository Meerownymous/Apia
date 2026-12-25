namespace Apia.Memory.Blobs;

/// <summary>Content that finishes the work before it opens its stream.</summary>
public sealed class StreamDelayingContent(IContent inner, Func<Task> workAhead)
    : ContentEnvelope(async () =>
    {
        await workAhead();
        return await inner.Stream();
    });
