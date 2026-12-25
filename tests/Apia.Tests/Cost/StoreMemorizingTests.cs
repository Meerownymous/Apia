using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch.Questions;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;
using Apia.Ram;
using Apia.Tests.Counting;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Cost;

/// <summary>
/// Tests that the branches of a memorizing share what they know of a class, so each class is examined only once.
/// </summary>
public sealed class StoreMemorizingTests
{
    [Fact]
    public async Task NewBranch_ComparesByTheSameShownValues_AsTheBranchBefore()
    {
        var askedResults = new List<object?>();
        var identities = new ExampleBlueprint()
            .Identities();
        var stores = new RamStores(
            identities,
            new RamWritingChangeSet()
        );
        var memorizing = new StoreMemorizing(
            stores,
            identities,
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            new StoreCommit(stores),
            new RevisionIds(),
            new ResultNotingShownValues(new ReadableValues(), askedResults)
        );
        foreach (var _ in Enumerable.Range(0, 2))
            await memorizing.NewBranch()
                .Recall()
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                );

        Assert.Equal([0, 0], askedResults);
    }
}
