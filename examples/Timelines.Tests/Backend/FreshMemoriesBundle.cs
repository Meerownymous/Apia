using Apia.Test.Shared.Backends;
using Timelines.Backend;

namespace Timelines.Tests.Backend;

/// <summary>Fresh memories of timelines on every backend.</summary>
public sealed class FreshMemoriesBundle()
    : FreshMemoriesBundleEnvelope(
        () => new RamTimelineMemory(),
        directory => new FileTimelineMemory(directory),
        (connection, schema) => new PostgresTimelineMemory(connection, schema)
    );
