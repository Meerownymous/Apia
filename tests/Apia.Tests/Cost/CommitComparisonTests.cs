using Apia.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Cost;

/// <summary>What a commit's comparison costs, counted in questions asked of the store and queries asked again.</summary>
public sealed class CommitComparisonTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public async Task Commit_AsksTheStoreOnce_HoweverManyIdsTheBranchRead(int read)
    {
        var asked = new List<IReadOnlyCollection<Guid>>();
        var identities = new ExampleIdentities();
        var warps = new EmptyWarps();
        var writings = new RamStagedWritings();
        var stores = new RecordedStores(
            new RamStores(identities, writings),
            asked
        );
        var guard = new ProcessGuard(
            new SemaphoreSlim(1, 1)
        );
        var queued = new QueuedStores(guard, stores);
        var branches = new StoreBranches(
            queued,
            identities,
            warps,
            new EmptyBlobs(),
            new RamContents(),
            new QueuedCommitStep(
                guard,
                new RamCommitStep(
                    writings,
                    new ComparedCommitStep(
                        stores,
                        new StoreCommitStep(stores)
                    )
                )
            )
        );
        var posts = Enumerable.Range(0, read)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seeding = branches.Branch();
        foreach (var post in posts)
            await seeding.Save(post);
        await seeding.Commit();
        var branch = branches.Branch();
        foreach (var post in posts)
            await branch.Entity<Post>(post.PostId);
        await branch.Save(posts[0] with { Content = "rewritten" });
        asked.Clear();
        await branch.Commit();

        Assert.Single(asked);
    }

    [Fact]
    public async Task Commit_LeavesAQuestionUnaskedAgain_WhenNoTypeItOpenedWasWrittenSince()
    {
        var memory = new RamMemory(new ExampleIdentities(), new EmptyWarps());
        var askings = new List<Guid>();
        var asking = memory.Branches()
            .Branch();
        await asking
            .Recall()
            .Projection(
                new TalliedPostCountQuery(Guid.NewGuid(), askings)
            );
        var elsewhere = memory.Branches()
            .Branch();
        await elsewhere.Save(
            new User(Guid.NewGuid(), "Ralph")
        );
        await elsewhere.Commit();
        await asking.Save(
            new Measurement(Guid.NewGuid(), 1)
        );
        await asking.Commit();

        Assert.Single(askings);
    }

    [Fact]
    public async Task Commit_AsksAQuestionAgain_WhenATypeItOpenedWasWrittenSince()
    {
        var memory = new RamMemory(new ExampleIdentities(), new EmptyWarps());
        var askings = new List<Guid>();
        var asking = memory.Branches()
            .Branch();
        await asking
            .Recall()
            .Projection(
                new TalliedPostCountQuery(Guid.NewGuid(), askings)
            );
        var elsewhere = memory.Branches()
            .Branch();
        await elsewhere.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await elsewhere.Commit();
        await asking.Save(
            new Measurement(Guid.NewGuid(), 1)
        );
        await asking.Commit();

        Assert.Equal(2, askings.Count);
    }
}
