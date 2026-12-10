using Apia.Memory.Blobs;

namespace Timelines.Tests.Races;

/// <summary>The given content, which runs the given work as it begins to stream.</summary>
public sealed class WorkRunningContent(Func<Task> work, IContent inner)
    : ContentEnvelope(async () =>
    {
        await work();
        return await inner.Stream();
    });
