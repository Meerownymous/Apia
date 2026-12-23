using Apia.File;
using Apia.Postgres;
using Apia.Ram;
using Apia.Test.Shared.Backends;
using Timelines.Backend;

namespace Timelines.Tests.Backend;

/// <summary>Fresh memories of timelines on every backend.</summary>
public sealed class FreshMemoriesBundle()
    : FreshMemoriesBundleEnvelope(
        () =>
            new RamMemory(
                new TimelineBlueprint(new RamContents())
            ),
        directory =>
            new FileMemory(
                directory,
                new TimelineBlueprint(
                    new FileContents(
                        Path.Combine(directory, "contents")
                    )
                )
            ),
        (connection, schema) =>
            new PostgresMemory(
                connection,
                schema,
                new TimelineBlueprint(
                    new PostgresContents(connection, schema)
                )
            )
    );
