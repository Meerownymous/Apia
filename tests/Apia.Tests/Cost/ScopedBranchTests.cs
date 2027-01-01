using Apia.Memory;
using Apia.Ram;
using Apia.Memory.Scope;
using Apia.Test.Shared;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Cost;

public sealed class ScopedBranchTests
{
    [Fact]
    public async Task Save_ReadsNothingMore_WhenTheBranchReadTheEntity()
    {
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "mine", 0, DateTime.UnixEpoch);
        var memorizing = new IdNotingStoreMemorizing(askedIds);
        await AssertMemory.Commits(() => memorizing.Commit(branch => branch.Save(post)));
        var branch = new ScopedMemorizing(
            memorizing,
            new AuthorScopes(post.AuthorId)
        ).NewBranch();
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
        var memorizing = new IdNotingStoreMemorizing(askedIds);
        await AssertMemory.Commits(() => memorizing.Commit(branch => branch.Save(post)));
        var branch = new ScopedMemorizing(
            memorizing,
            new AuthorScopes(post.AuthorId)
        ).NewBranch();
        await branch.Entities<Post>()
            .Entity(post.PostId);
        askedIds.Clear();
        await branch.Delete<Post>(post.PostId);

        Assert.Empty(askedIds);
    }

    [Fact]
    public async Task Delete_Throws_WhenTheBranchReadAnEntityOutsideTheScope()
    {
        var memory = new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()));
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UnixEpoch);
        var plantingBranch = memory.NewBranch();
        await plantingBranch.Save(post);
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var branch =
            memory.Scoped(new AuthorScopes(Guid.NewGuid()))
                .NewBranch();
        await branch.Entities<Post>()
            .Entity(post.PostId);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await branch.Delete<Post>(post.PostId));
    }
}
