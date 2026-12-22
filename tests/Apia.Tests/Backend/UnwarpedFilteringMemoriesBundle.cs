using Apia.Memory.Store;
using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories over every backend whose posts allow unwarped filtering.</summary>
public sealed class UnwarpedFilteringMemoriesBundle : TheoryData<IFreshMemories>
{
    public UnwarpedFilteringMemoriesBundle()
    {
        Add(
            new FreshRamMemories([new UnwarpedFilteringFeature()])
        );
        Add(
            new FreshFileMemories([new UnwarpedFilteringFeature()])
        );
        Add(
            new FreshPostgresMemories(
                new PostgresServer(),
                [new UnwarpedFilteringFeature()]
            )
        );
    }
}
