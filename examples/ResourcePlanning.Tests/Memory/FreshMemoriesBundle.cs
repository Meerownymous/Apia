using Apia.File;
using Apia.Postgres;
using Apia.Ram;
using Apia.Test.Shared.Backends;
using ResourcePlanning.Memory;

namespace ResourcePlanning.Tests.Memory;

/// <summary>Fresh memories of a department on every backend.</summary>
public sealed class FreshMemoriesBundle()
    : FreshMemoriesBundleEnvelope(
        () => new RamMemory(new DepartmentBlueprint()),
        directory =>
            new FileMemory(
                directory,
                new DepartmentBlueprint()
            ),
        (connection, schema) =>
            new PostgresMemory(
                connection,
                schema,
                new DepartmentBlueprint()
            )
    );
