using Apia.Memory;
using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Test.Shared.Backends;

/// <summary>Fresh memories on every backend, Postgres where APIA_POSTGRES_CONNECTION names a database.</summary>
public abstract class FreshMemoriesBundleEnvelope : TheoryData<IFreshMemories>
{
    /// <summary>The fresh memories that the given functions make on RAM, in a directory and in a Postgres schema.</summary>
    public FreshMemoriesBundleEnvelope(
        Func<IMemory> ramMemory,
        Func<string, IMemory> directoryAsMemory,
        Func<string, string, IMemory> postgresMemory
    )
    {
        Add(
            new FreshRamMemories(ramMemory)
        );
        Add(
            new FreshFileMemories(directoryAsMemory)
        );
        Add(
            new FreshPostgresMemories(
                new PostgresServer(),
                postgresMemory
            )
        );
    }
}
