using Apia.Memory.Store;
using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>
/// Fresh memories over every backend that refuse a condition outside the language: on own stores, with posts
/// apart or seldom written, with a read-only recall.
/// </summary>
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
