namespace Apia.Memory.Blobs;

/// <summary>Content that finishes the work before it opens or writes its raw data.</summary>
public sealed class StreamDelayingContent(IContent inner, Func<Task> workAhead)
    : ContentEnvelope(
        async () =>
        {
            await workAhead();
            return await inner.RawData();
        },
        async (contents, location) =>
        {
            await workAhead();
            await inner.WriteTo(contents, location);
        }
    );
