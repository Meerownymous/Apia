using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using Timelines.Memory;

namespace Timelines.Tests.Memory;

/// <summary>Empty memories of timelines, one for each backend.</summary>
public sealed class FreshMemoriesBundle()
    : EnumerableEnvelope<object[]>(
        new FreshMemoriesPerBackend(new TimelineBlueprint())
    );
