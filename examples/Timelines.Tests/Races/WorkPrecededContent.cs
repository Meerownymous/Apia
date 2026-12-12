using Apia.Memory.Blobs;

namespace Timelines.Tests.Races;

/// <summary>The given content, whose stream is handed out once the given work has run.</summary>
public sealed class WorkPrecededContent(Func<Task> work, IContent inner)
    : ContentEnvelope(async () =>
    {
        await work();
        return await inner.Stream();
    });
