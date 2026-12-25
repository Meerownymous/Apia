using Apia.Memory.Store;
using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories of every backend that refuse a condition outside the condition language.</summary>
// Some keep posts in an added store or as seldom written entities, and one has a read-only recall.
public sealed class ConditionVerifyingMemoriesBundle : TheoryData<IFreshMemories>
{
    public ConditionVerifyingMemoriesBundle()
    {
        Add(new FreshRamMemories());
        Add(new PostStoreRamMemories());
        Add(new FreshFileMemories());
        Add(new PostStoreFileMemories());
        Add(
            new FreshRamMemories([new SeldomWrittenFeature()])
        );
        Add(
            new FreshFileMemories([new SeldomWrittenFeature()])
        );
        Add(
            new FreshPostgresMemories(new PostgresServer())
        );
        Add(
            new PostStorePostgresMemories(new PostgresServer())
        );
        Add(
            new ReadOnlyRecallMemories(new PostgresServer())
        );
        Add(
            new FreshPostgresMemories(
                new PostgresServer(),
                [new SeldomWrittenFeature()]
            )
        );
    }
}
