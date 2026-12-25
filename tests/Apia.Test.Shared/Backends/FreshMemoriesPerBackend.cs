using Apia.File;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Postgres;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Test.Shared.Backends;

/// <summary>Empty memories for a theory, one for each backend.</summary>
// Postgres takes part only if APIA_POSTGRES_CONNECTION names a database.
public sealed class FreshMemoriesPerBackend(
    Func<IMemory> ramMemory,
    Func<string, IMemory> directoryAsMemory,
    Func<string, string, IMemory> postgresMemory
) : EnumerableEnvelope<object[]>(
    new TheoryData<IFreshMemories>(
        new FreshRamMemories(ramMemory),
        new FreshFileMemories(directoryAsMemory),
        new FreshPostgresMemories(new PostgresServer(), postgresMemory)
    )
)
{
    /// <summary>The memories of the given blueprints, without warps.</summary>
    public FreshMemoriesPerBackend(params IBlueprint[] blueprints) : this(new EmptyWarps(), blueprints) { }

    /// <summary>The memories of the blueprints that answer queries through the given warps.</summary>
    public FreshMemoriesPerBackend(IWarps warps, params IBlueprint[] blueprints) : this(
        () => new RamMemory(warps, blueprints),
        directory => new FileMemory(directory, warps, blueprints),
        (connection, schema) => new PostgresMemory(connection, schema, warps, blueprints)
    )
    { }
}
