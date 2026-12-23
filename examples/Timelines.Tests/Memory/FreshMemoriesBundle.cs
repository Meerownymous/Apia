using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using Timelines.Memory;

namespace Timelines.Tests.Memory;

/// <summary>Fresh memories of timelines on every backend.</summary>
public sealed class FreshMemoriesBundle()
    : EnumerableEnvelope<object[]>(
        new FreshMemoriesPerBackend(new TimelineBlueprint())
    );
