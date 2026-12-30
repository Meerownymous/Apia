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
        foreach (var memories in
            new FeaturelessMemoriesBundle()
                .Concat<IFreshMemories>(
                    [
                        new FreshRamMemories([new SeldomWrittenFeature()]),
                        new FreshFileMemories([new SeldomWrittenFeature()]),
                        new FreshPostgresMemories(
                            new PostgresServer(),
                            [new SeldomWrittenFeature()]
                        )
                    ]
                )
        )
            Add(memories);
    }
}
