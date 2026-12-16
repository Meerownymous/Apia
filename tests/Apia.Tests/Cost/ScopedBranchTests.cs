using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Memory.Scope;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Scoping;
using Xunit;
using Apia.Memory.Branch.Counts;

namespace Apia.Tests.Cost;

/// <summary>What a save and a removal behind a scope cost the store, counted in reads by id.</summary>
public sealed class ScopedBranchTests
{
    [Fact]
    public async Task Save_ReadsNothingMore_WhenTheBranchReadTheEntity()
    {
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "mine", 0, DateTime.UnixEpoch);
        var branch = await AuthorScopedBranch(askedIds, post);
        await branch.Entities<Post>()
            .Entity(post.PostId);
        askedIds.Clear();
        await branch.Save(post with { Content = "still mine" });

        Assert.Empty(askedIds);
    }

    [Fact]
    public async Task Delete_ReadsNothingMore_WhenTheBranchReadTheEntity()
    {
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "mine", 0, DateTime.UnixEpoch);
        var branch = await AuthorScopedBranch(askedIds, post);
        await branch.Entities<Post>()
            .Entity(post.PostId);
        askedIds.Clear();
        await branch.Delete<Post>(post.PostId);

        Assert.Empty(askedIds);
    }

    [Fact]
    public async Task Delete_Throws_WhenTheBranchReadAnEntityOutsideTheScope()
    {
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UnixEpoch);
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var branch =
            memory.Scoped(
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            ).NewBranch();
        await branch.Entities<Post>()
            .Entity(post.PostId);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await branch.Delete<Post>(post.PostId));
    }

    /// <summary>
    /// A branch within the scope of the author of the stored post, on stores that note every id they are asked for.
    /// </summary>
    private static async Task<IBranch> AuthorScopedBranch(List<IReadOnlyCollection<Guid>> askedIds, Post post)
    {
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
        var seedingBranch = memorizing.NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        return new ScopedMemorizing(
            memorizing,
            new EmptyScopes()
                .With(
                    new AuthorScope(post.AuthorId)
                )
        ).NewBranch();
    }
}
