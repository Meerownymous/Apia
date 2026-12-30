using Apia.File;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Postgres;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Test.Shared.Backends;

/// <summary>Empty memories, one for each backend.</summary>
// Postgres is only used if APIA_POSTGRES_CONNECTION names a database.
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
    /// <summary>Memories of the given blueprints, without warps.</summary>
    public FreshMemoriesPerBackend(params IBlueprint[] blueprints) : this(new EmptyWarps(), blueprints) { }

    public FreshMemoriesPerBackend(IWarps warps, params IBlueprint[] blueprints) : this(
        () => new RamMemory(warps, blueprints),
        directory => new FileMemory(directory, warps, blueprints),
        (connection, schema) => new PostgresMemory(connection, schema, warps, blueprints)
    )
    { }
}
