using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Cost;

/// <summary>What a commit's comparison costs, counted in ids asked of the store and queries asked again.</summary>
public sealed class CommitComparisonTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public async Task Commit_AsksTheStoreNothing_WhenEveryReadStands(int read)
    {
        var asked = new List<IReadOnlyCollection<Guid>>();
        var identities = new ExampleBlueprint()
            .Identities();
        var writings = new RamStagedWritings();
        var stores = new IdNotingStores(
            new RamStores(identities, writings),
            asked
        );
        var guard = new ProcessGuard(
            new SemaphoreSlim(1, 1)
        );
        var inTurn = new TurnTakingStores(guard, stores);
        var branches = new StoreBranches(
            inTurn,
            identities,
            new TurnTakingCommit(
                guard,
                new WritingPublishingCommit(
                    writings,
                    new StoreCommit(stores)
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

        Assert.Empty(asked);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public async Task Commit_AsksTheStoreOnce_WhenAReadMoved(int read)
    {
        var asked = new List<IReadOnlyCollection<Guid>>();
        var identities = new ExampleBlueprint()
            .Identities();
        var writings = new RamStagedWritings();
        var stores = new IdNotingStores(
            new RamStores(identities, writings),
            asked
        );
        var guard = new ProcessGuard(
            new SemaphoreSlim(1, 1)
        );
        var inTurn = new TurnTakingStores(guard, stores);
        var branches = new StoreBranches(
            inTurn,
            identities,
            new TurnTakingCommit(
                guard,
                new WritingPublishingCommit(
                    writings,
                    new StoreCommit(stores)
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
        var overtaking = branches.Branch();
        await overtaking.Save(posts[0] with { Content = "overtaken" });
        await overtaking.Commit();
        await branch.Save(posts[0] with { Content = "rewritten" });
        asked.Clear();
        await branch.Commit();

        Assert.Single(asked);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_LeavesAQuestionUnaskedAgain_WhenNoEntityItOpenedWasWrittenSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var askings = new List<Guid>();
        var asking = memory.Branches()
            .Branch();
        await asking.Projection(
            new AuthorNotingPostCountQuery(Guid.NewGuid(), askings)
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

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_AsksAQuestionAgain_WhenAnEntityItOpenedWasWrittenSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var askings = new List<Guid>();
        var asking = memory.Branches()
            .Branch();
        await asking.Projection(
            new AuthorNotingPostCountQuery(Guid.NewGuid(), askings)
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
