using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>The theory memories that keep their data after the process ends.</summary>
// These are File, and Postgres if APIA_POSTGRES_CONNECTION names a database.
public sealed class DurableTheoryMemoryBundle : TheoryData<ITheoryMemory>
{
    /// <summary>The durable theory memories without warps.</summary>
    public DurableTheoryMemoryBundle()
    {
        Add(new FileTheoryMemory());
        Add(
            new PostgresTheoryMemory(new PostgresServer())
        );
    }
}
