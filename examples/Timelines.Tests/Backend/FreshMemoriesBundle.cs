using Apia.File;
using Apia.Postgres;
using Apia.Ram;
using Apia.Test.Shared.Backends;
using Timelines.Backend;

namespace Timelines.Tests.Backend;

/// <summary>Fresh memories of timelines on every backend.</summary>
public sealed class FreshMemoriesBundle()
    : FreshMemoriesBundleEnvelope(
        () => new RamMemory(new TimelineBlueprint()),
        directory =>
            new FileMemory(
                directory,
                new TimelineBlueprint()
            ),
        (connection, schema) =>
            new PostgresMemory(
                connection,
                schema,
                new TimelineBlueprint()
            )
    );
