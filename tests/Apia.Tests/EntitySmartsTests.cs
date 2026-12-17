using Apia.Memory;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests;

public sealed class EntitySmartsTests
{
    [Fact]
    public async Task Entity_GivesWhatTheBranchHolds()
    {
        var branch = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        ).NewBranch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "staged", 0, DateTime.UnixEpoch);
        await branch.Save(post);

        Assert.Equal(
            "staged",
            await branch.Entities<Post>()
                .Entity(post.PostId)
                .Match(found => found.Content, _ => "NotFound")
        );
    }

    [Fact]
    public async Task All_GivesWhatTheBranchHolds()
    {
        var branch = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        ).NewBranch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "staged", 0, DateTime.UnixEpoch);
        await branch.Save(post);

        Assert.Equal(
            [post],
            await branch.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Matching_GivesWhatTheBranchHoldsAndTheConditionMeets()
    {
        var branch = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        ).NewBranch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "met", 0, DateTime.UnixEpoch);
        await branch.Save(post);
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "missed", 0, DateTime.UnixEpoch)
        );

        Assert.Equal(
            [post],
            await branch.Entities<Post>()
                .Matching(each => each.AuthorId == post.AuthorId)
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Entity_FindsNothingInAnEmptyMemory() =>
        Assert.True(
            await new DeterminismVerifyingMemory(
                new RamMemory(new ExampleBlueprint())
            ).Entities<Post>()
                .Entity(Guid.NewGuid())
                .Match(_ => false, notFound => true)
        );

    [Fact]
    public async Task All_GivesNothingOfAnEmptyMemory() =>
        Assert.Empty(
            await new DeterminismVerifyingMemory(
                new RamMemory(new ExampleBlueprint())
            ).Entities<Post>()
                .All()
                .ToListAsync()
        );

    [Fact]
    public async Task Matching_GivesNothingOfAnEmptyMemory() =>
        Assert.Empty(
            await new DeterminismVerifyingMemory(
                new RamMemory(new ExampleBlueprint())
            ).Entities<Post>()
                .Matching(post => post.LikeCount == 0)
                .ToListAsync()
        );

    [Fact]
    public async Task Entity_GivesWhatTheRecallHolds()
    {
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
        var branch = memory.NewBranch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "committed", 0, DateTime.UnixEpoch);
        await branch.Save(post);
        await branch.Commit();

        Assert.Equal(
            "committed",
            await memory.Recall()
                .Entities<Post>()
                .Entity(post.PostId)
                .Match(found => found.Content, _ => "NotFound")
        );
    }

    [Fact]
    public async Task All_GivesWhatTheRecallHolds()
    {
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
        var branch = memory.NewBranch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "committed", 0, DateTime.UnixEpoch);
        await branch.Save(post);
        await branch.Commit();

        Assert.Equal(
            [post],
            await memory.Recall()
                .Entities<Post>()
                .All()
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Matching_GivesWhatTheRecallHoldsAndEveryConditionMeets()
    {
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
        var branch = memory.NewBranch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 3, DateTime.UnixEpoch);
        await branch.Save(post);
        await branch.Save(post with { PostId = Guid.NewGuid(), LikeCount = 0 });
        await branch.Commit();

        Assert.Equal(
            [post],
            await memory.Recall()
                .Entities<Post>()
                .Matching(each => each.AuthorId == post.AuthorId, each => each.LikeCount > 0)
                .ToListAsync()
        );
    }

    [Fact]
    public async Task EntityOrThrow_NamesTheIdThatHoldsNothing()
    {
        var id = Guid.NewGuid();

        Assert.Equal(
            $"There is no Post with the id {id}.",
            (await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                new RamMemory(new ExampleBlueprint()).Entities<Post>()
                    .EntityOrThrow(id)
            )).Message
        );
    }
}
