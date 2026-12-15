namespace Apia.Memory.Blobs;

/// <summary>The given content, which runs the work to its end before it gives its stream.</summary>
public sealed class StreamDelayingContent(IContent inner, Func<Task> workAhead)
    : ContentEnvelope(async () =>
    {
        await workAhead();
        return await inner.Stream();
    });
