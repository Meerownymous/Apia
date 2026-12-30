using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories of every backend whose posts have no feature.</summary>
// Some keep posts in an added store, and one has a read-only recall.
public sealed class FeaturelessMemoriesBundle : TheoryData<IFreshMemories>
{
    public FeaturelessMemoriesBundle()
    {
        Add(new FreshRamMemories());
        Add(new PostStoreRamMemories());
        Add(new FreshFileMemories());
        Add(new PostStoreFileMemories());
        Add(new FreshPostgresMemories(new PostgresServer()));
        Add(new PostStorePostgresMemories(new PostgresServer()));
        Add(new ReadOnlyRecallMemories(new PostgresServer()));
    }
}
