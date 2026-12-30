using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>Theory memories that keep their data after the process ends.</summary>
// These are File and, if APIA_POSTGRES_CONNECTION names a database, Postgres.
public sealed class DurableTheoryMemoryBundle : TheoryData<ITheoryMemory>
{
    public DurableTheoryMemoryBundle()
    {
        Add(new FileTheoryMemory());
        Add(new PostgresTheoryMemory(new PostgresServer()));
    }
}
