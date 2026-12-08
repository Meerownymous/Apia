using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Every backend in its short composition, an unreachable one included so it is named.</summary>
public sealed class IdentifiedBackends : TheoryData<IIdentifiedMemories>
{
    public IdentifiedBackends()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Add(new IdentifiedRamMemories());
        Add(new IdentifiedFileMemories());
        Add(
            connection.Length == 0
                ? new UnreachableIdentifiedPostgres(
                    "APIA_POSTGRES_CONNECTION is not set, so no database was available to run against"
                )
                : new IdentifiedPostgresMemories(connection)
        );
    }
}
