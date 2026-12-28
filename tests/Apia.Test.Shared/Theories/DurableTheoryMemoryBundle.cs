using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Test.Shared.Theories;

/// <summary>Theory memories that keep their data after the process ends.</summary>
// File, and Postgres if APIA_POSTGRES_CONNECTION names a database.
public sealed class DurableTheoryMemoryBundle : TheoryData<ITheoryMemory>
{
    public DurableTheoryMemoryBundle()
    {
        Add(new FileTheoryMemory());
        Add(new PostgresTheoryMemory(new PostgresServer()));
    }
}
