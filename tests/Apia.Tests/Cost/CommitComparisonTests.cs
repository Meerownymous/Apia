using Apia.Identity;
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
using Apia.Memory.Branch.Counts;

namespace Apia.Tests.Cost;

/// <summary>What a commit's comparison costs, counted in ids asked of the store and queries asked again.</summary>
public sealed class CommitComparisonTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public async Task Commit_AsksTheStoreNothing_WhenEveryReadStands(int read)
    {
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        var identities = new ExampleBlueprint()
            .Identities();
        var changeSet = new RamWritingChangeSet();
        var stores = new IdNotingStores(
            new RamStores(identities, changeSet),
            askedIds
        );
        var guard = new ProcessGuard(
            new SemaphoreSlim(1, 1)
        );
        var memorizing = new StoreMemorizing(
            new TurnTakingStores(guard, stores),
            identities,
            new TurnTakingCommit(
                guard,
                new WritingPublishingCommit(
                    changeSet,
                    new StoreCommit(
                        stores,
                        new StoreCommitCounts(
                            new RamStore<CommitCount>(
                                new AsIdentity<CommitCount>(count => count.Id),
                                changeSet
                            )
                        )
                    )
                )
            )
        );
        var posts = Enumerable.Range(0, read)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seedingBranch = memorizing.NewBranch();
        foreach (var post in posts)
            await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var branch = memorizing.NewBranch();
        foreach (var post in posts)
            await branch.Entities<Post>()
                .Entity(post.PostId);
        await branch.Save(posts[0] with { Content = "rewritten" });
        askedIds.Clear();
        await branch.Commit();

        Assert.Empty(askedIds);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public async Task Commit_AsksTheStoreOnce_WhenAReadMoved(int read)
    {
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        var identities = new ExampleBlueprint()
            .Identities();
        var changeSet = new RamWritingChangeSet();
        var stores = new IdNotingStores(
            new RamStores(identities, changeSet),
            askedIds
        );
        var guard = new ProcessGuard(
            new SemaphoreSlim(1, 1)
        );
        var memorizing = new StoreMemorizing(
            new TurnTakingStores(guard, stores),
            identities,
            new TurnTakingCommit(
                guard,
                new WritingPublishingCommit(
                    changeSet,
                    new StoreCommit(
                        stores,
                        new StoreCommitCounts(
                            new RamStore<CommitCount>(
                                new AsIdentity<CommitCount>(count => count.Id),
                                changeSet
                            )
                        )
                    )
                )
            )
        );
        var posts = Enumerable.Range(0, read)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seedingBranch = memorizing.NewBranch();
        foreach (var post in posts)
            await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var branch = memorizing.NewBranch();
        foreach (var post in posts)
            await branch.Entities<Post>()
                .Entity(post.PostId);
        var overtakingBranch = memorizing.NewBranch();
        await overtakingBranch.Save(posts[0] with { Content = "overtaken" });
        await overtakingBranch.Commit();
        await branch.Save(posts[0] with { Content = "rewritten" });
        askedIds.Clear();
        await branch.Commit();

        Assert.Single(askedIds);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_LeavesAQuestionUnaskedAgain_WhenNoEntityItOpenedWasWrittenSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var askings = new List<Guid>();
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new AuthorNotingCountQuery(Guid.NewGuid(), askings)
            );
        var elsewhere = memory.NewBranch();
        await elsewhere.Save(
            new User(Guid.NewGuid(), "Ralph")
        );
        await elsewhere.Commit();
        await askingBranch.Save(
            new Measurement(Guid.NewGuid(), 1)
        );
        askings.Clear();
        await askingBranch.Commit();

        Assert.Empty(askings);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_AsksAQuestionAgain_WhenAnEntityItOpenedWasWrittenSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var askings = new List<Guid>();
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new AuthorNotingCountQuery(Guid.NewGuid(), askings)
            );
        var elsewhere = memory.NewBranch();
        await elsewhere.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await elsewhere.Commit();
        await askingBranch.Save(
            new Measurement(Guid.NewGuid(), 1)
        );
        askings.Clear();
        await askingBranch.Commit();

        // The verifying memory asked twice, so the branch noted two questions and asks both again.
        Assert.Equal(2, askings.Count);
    }
}
