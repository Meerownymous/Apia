using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared;
using Apia.Test.Shared.Planting;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class HeldRecallTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task BranchRecall_Entity_SeesEachSave_WhenHeldSinceTheStart(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        var recall = branch.Recall();
        foreach (var _ in Enumerable.Range(0, 2))
        {
            var read = await AssertRecall.Finds(() =>
                recall.Entities<Post>()
                    .Entity(post.PostId)
            );
            await branch.Save(read with { Content = $"{read.Content}!" });
        }
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            "liked!!",
            (
                await AssertMemory.Finds(() =>
                    memory.Entities<Post>()
                        .Entity(post.PostId)
                )
            ).Content
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopedBranchRecall_Entity_SeesEachSave_WhenHeldSinceTheStart(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        var branch = memory.Scoped(new OwnerScopes<Post>(written => written.AuthorId, post.AuthorId))
            .NewBranch();
        var recall = branch.Recall();
        foreach (var _ in Enumerable.Range(0, 2))
        {
            var read = await AssertRecall.Finds(() =>
                recall.Entities<Post>()
                    .Entity(post.PostId)
            );
            await branch.Save(read with { Content = $"{read.Content}!" });
        }
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            "liked!!",
            (
                await AssertMemory.Finds(() =>
                    memory.Entities<Post>()
                        .Entity(post.PostId)
                )
            ).Content
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopedBranchRecallEntities_Entity_SeesEachSave_WhenHeldSinceTheStart(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        var branch = memory.Scoped(new OwnerScopes<Post>(written => written.AuthorId, post.AuthorId))
            .NewBranch();
        var posts = branch.Recall()
            .Entities<Post>();
        foreach (var _ in Enumerable.Range(0, 2))
        {
            var read = await AssertRecall.Finds(() =>
                posts.Entity(post.PostId)
            );
            await branch.Save(read with { Content = $"{read.Content}!" });
        }
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            "liked!!",
            (
                await AssertMemory.Finds(() =>
                    memory.Entities<Post>()
                        .Entity(post.PostId)
                )
            ).Content
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task ScopedBranchRecall_Entity_ReturnsNotFound_WhenHeldSinceBeforeTheDeletion(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        var branch = memory.Scoped(new OwnerScopes<Post>(written => written.AuthorId, post.AuthorId))
            .NewBranch();
        var recall = branch.Recall();
        await recall.Entities<Post>()
            .Entity(post.PostId);
        await branch.Delete<Post>(post.PostId);

        Assert.True(
            await recall.Entities<Post>()
                .Entity(post.PostId)
                .Match(_ => false, missing => true)
        );
    }
}
