using Apia.File;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Postgres;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Test.Shared.Backends;

/// <summary>Fresh memories for a theory, one for each backend, Postgres where APIA_POSTGRES_CONNECTION names a database.</summary>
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
    /// <summary>The fresh memories built from the given blueprints.</summary>
    public FreshMemoriesPerBackend(params IBlueprint[] blueprints) : this(new EmptyWarps(), blueprints) { }

    /// <summary>The fresh memories built from the blueprints, which answer queries through the given warps.</summary>
    public FreshMemoriesPerBackend(IWarps warps, params IBlueprint[] blueprints) : this(
        () => new RamMemory(warps, blueprints),
        directory => new FileMemory(directory, warps, blueprints),
        (connection, schema) => new PostgresMemory(connection, schema, warps, blueprints)
    )
    { }
}
