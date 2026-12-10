using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Cost;

/// <summary>What a commit's comparison costs its store, counted in questions.</summary>
public sealed class CommitComparisonTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public async Task Commit_AsksTheStoreNothing_WhenEveryReadStands(int read)
    {
        var asked = new List<IReadOnlyCollection<Guid>>();
        var identities = new ExampleIdentities();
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
        var identities = new ExampleIdentities();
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
}
