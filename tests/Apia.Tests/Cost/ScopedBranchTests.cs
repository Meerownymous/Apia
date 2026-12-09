using Apia.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Scope;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Cost;

/// <summary>What a removal behind a scope costs its store, counted in reads by id.</summary>
public sealed class ScopedBranchTests
{
    [Fact]
    public async Task Delete_ReadsNothingMore_WhenTheBranchReadTheEntity()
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
        var branches = new StoreBranches(
            new TurnTakingStores(guard, stores),
            identities,
            warps,
            new EmptyBlobs(),
            new RamContents(),
            new TurnTakingCommitStep(
                guard,
                new RamCommitStep(
                    writings,
                    new ReadComparingCommitStep(
                        stores,
                        new StoreCommitStep(stores)
                    )
                )
            )
        );
        var author = Guid.NewGuid();
        var post = new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UnixEpoch);
        var seeding = branches.Branch();
        await seeding.Save(post);
        await seeding.Commit();
        var branch =
            new ScopedBranches<Guid>(
                branches,
                warps,
                new EmptyScopes<Guid>()
                    .With(new AuthorScope()),
                author
            )
                .Branch();
        await branch.Entity<Post>(post.PostId);
        asked.Clear();
        await branch.Delete<Post>(post.PostId);

        Assert.Empty(asked);
    }

    [Fact]
    public async Task Delete_Throws_WhenTheBranchReadAnEntityOutsideTheScope()
    {
        var memory = new RamMemory(new ExampleIdentities(), new EmptyWarps());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UnixEpoch);
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(post);
        await seeding.Commit();
        var branch =
            new ScopedMemory<Guid>(
                memory,
                new EmptyWarps(),
                new EmptyScopes<Guid>()
                    .With(new AuthorScope()),
                Guid.NewGuid()
            )
                .Branches()
                .Branch();
        await branch.Entity<Post>(post.PostId);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await branch.Delete<Post>(post.PostId));
    }
}
