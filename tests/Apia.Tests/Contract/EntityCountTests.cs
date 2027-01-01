using Apia.Memory.Blobs;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Scoping;
using Apia.Tests.Storing;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class EntityCountTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Result_IsTheNumberOfMatchingEntities(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        await AssertMemory.Commits(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(new Post(Guid.NewGuid(), author, "first", 0, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), author, "second", 5, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "third", 5, DateTime.UnixEpoch));
            })
        );

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(new CountQuery<Post>(post => post.AuthorId == author, post => post.LikeCount > 3))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Result_IsTheNumberOfAll_WithoutACondition(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await AssertMemory.Commits(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "second", 0, DateTime.UnixEpoch));
            })
        );

        Assert.Equal(
            2,
            await memory.Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Result_IsZero_BeforeTheFirstCommit(IFreshMemories memories) =>
        Assert.Equal(
            0,
            await memories.Memory(new EmptyWarps())
                .Recall()
                .Projection(new CountQuery<Post>())
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Result_HoldsWhatTheBranchSaved_BeforeItsCommit(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "staged", 0, DateTime.UnixEpoch));

        Assert.Equal(
            1,
            await branch.Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Result_CountsWithinTheScope_ByAMatchingCondition(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        await AssertMemory.Commits(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(new Post(Guid.NewGuid(), author, "liked", 5, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), author, "unliked", 0, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 5, DateTime.UnixEpoch));
            })
        );

        Assert.Equal(
            1,
            await memory.Scoped(new OwnerScopes<Post>(post => post.AuthorId, author))
                .Recall()
                .Projection(new CountQuery<Post>(post => post.LikeCount > 3))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Result_CountsWithinTheScope_WhereItStatesNoCondition(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        await AssertMemory.Commits(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(new Post(Guid.NewGuid(), author, "hers", 0, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "his", 0, DateTime.UnixEpoch));
            })
        );

        Assert.Equal(
            1,
            await memory.Scoped(
                new EntityScopes<Post>(
                    post => post.AuthorId == author,
                    () => new None(typeof(Post))
                )
            ).Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Result_LeavesOutWhatAFeatureHides_WithoutACondition(IFreshMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps(),
            [new ValueHidingFeature("Content", "archived")]
        );
        await AssertMemory.Commits(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "archived", 5, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "shown", 5, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UnixEpoch));
            })
        );

        Assert.Equal(
            2,
            await memory.Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Result_LeavesOutWhatAFeatureHides_ByAMatchingCondition(IFreshMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps(),
            [new ValueHidingFeature("Content", "archived")]
        );
        await AssertMemory.Commits(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "archived", 5, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "shown", 5, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UnixEpoch));
            })
        );

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(new CountQuery<Post>(post => post.LikeCount > 3))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Result_LeavesOutWhatAFeatureHidesOnceItIsRead_WithoutACondition(IFreshMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps(),
            [new ReadValueHidingFeature("Content", "archived")]
        );
        await AssertMemory.Commits(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "archived", 5, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "shown", 5, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UnixEpoch));
            })
        );

        Assert.Equal(
            2,
            await memory.Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Result_LeavesOutWhatAFeatureHidesOnceItIsRead_ByAMatchingCondition(IFreshMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps(),
            [new ReadValueHidingFeature("Content", "archived")]
        );
        await AssertMemory.Commits(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "archived", 5, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "shown", 5, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UnixEpoch));
            })
        );

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(new CountQuery<Post>(post => post.LikeCount > 3))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Result_CountsBlobs(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await AssertMemory.Commits(() =>
            memory.Commit(branch =>
                branch.SaveBlob(
                    new Poster(Guid.NewGuid(), "Night"),
                    new MemoryStream([1, 2])
                )
            )
        );

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(new CountQuery<IBlob<Poster>>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Result_CountsByAConditionOutsideTheLanguage_WhereTheEntityAllowsIt(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await AssertMemory.Commits(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 0, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "other", 0, DateTime.UnixEpoch));
            })
        );

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(new CountQuery<Post>(post => post.Content.ToUpper() == "LIKED"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public Task Result_ThrowsOnAConditionOutsideTheLanguage_WhereTheEntityForbidsIt(IFreshMemories memories) =>
        Assert.ThrowsAsync<InvalidOperationException>(() =>
            memories.Memory(new EmptyWarps())
                .Recall()
                .Projection(new CountQuery<Post>(post => post.Content.ToUpper() == "LIKED"))
        );

    [SkippableTheory]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Result_CountsWithinAScopeOutsideTheLanguage_WhereTheEntityAllowsIt(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await AssertMemory.Commits(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "mine", 0, DateTime.UnixEpoch));
                await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "other", 0, DateTime.UnixEpoch));
            })
        );

        Assert.Equal(
            1,
            await memory.Scoped(new EntityScopes<Post>(post => post.Content.ToUpper() == "MINE"))
                .Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(ConditionVerifyingMemoriesBundle))]
    public Task Result_ThrowsWithinAScopeOutsideTheLanguage_WhereTheEntityForbidsIt(IFreshMemories memories) =>
        Assert.ThrowsAsync<InvalidOperationException>(() =>
            memories.Memory(new EmptyWarps())
                .Scoped(new MethodCallingAuthorScopes(Guid.NewGuid()))
                .Recall()
                .Projection(new CountQuery<Post>())
        );
}
