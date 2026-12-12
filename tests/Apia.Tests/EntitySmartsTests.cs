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
        )
            .Branches()
            .Branch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "staged", 0, DateTime.UnixEpoch);
        await branch.Save(post);

        Assert.Equal(
            "staged",
            await branch.Entity<Post>(post.PostId)
                .Match(found => found.Content, _ => "NotFound")
        );
    }

    [Fact]
    public async Task All_GivesWhatTheBranchHolds()
    {
        var branch = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        )
            .Branches()
            .Branch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "staged", 0, DateTime.UnixEpoch);
        await branch.Save(post);

        Assert.Equal(
            [post],
            await branch.All<Post>()
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Matching_GivesWhatTheBranchHoldsAndTheConditionMeets()
    {
        var branch = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        )
            .Branches()
            .Branch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "met", 0, DateTime.UnixEpoch);
        await branch.Save(post);
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "missed", 0, DateTime.UnixEpoch)
        );

        Assert.Equal(
            [post],
            await branch.Matching<Post>(each => each.AuthorId == post.AuthorId)
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Entity_FindsNothingInAnEmptyMemory() =>
        Assert.True(
            await new DeterminismVerifyingMemory(
                new RamMemory(new ExampleBlueprint())
            )
                .Entity<Post>(Guid.NewGuid())
                .Match(_ => false, notFound => true)
        );

    [Fact]
    public async Task All_GivesNothingOfAnEmptyMemory() =>
        Assert.Empty(
            await new DeterminismVerifyingMemory(
                new RamMemory(new ExampleBlueprint())
            )
                .All<Post>()
                .ToListAsync()
        );

    [Fact]
    public async Task Matching_GivesNothingOfAnEmptyMemory() =>
        Assert.Empty(
            await new DeterminismVerifyingMemory(
                new RamMemory(new ExampleBlueprint())
            )
                .Matching<Post>(post => post.LikeCount == 0)
                .ToListAsync()
        );

    [Fact]
    public async Task Entity_GivesWhatTheRecallHolds()
    {
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
        var branch = memory.Branches()
            .Branch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "committed", 0, DateTime.UnixEpoch);
        await branch.Save(post);
        await branch.Commit();

        Assert.Equal(
            "committed",
            await memory.Recall()
                .Entity<Post>(post.PostId)
                .Match(found => found.Content, _ => "NotFound")
        );
    }

    [Fact]
    public async Task All_GivesWhatTheRecallHolds()
    {
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
        var branch = memory.Branches()
            .Branch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "committed", 0, DateTime.UnixEpoch);
        await branch.Save(post);
        await branch.Commit();

        Assert.Equal(
            [post],
            await memory.Recall()
                .All<Post>()
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Matching_GivesWhatTheRecallHoldsAndEveryConditionMeets()
    {
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
        var branch = memory.Branches()
            .Branch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 3, DateTime.UnixEpoch);
        await branch.Save(post);
        await branch.Save(post with { PostId = Guid.NewGuid(), LikeCount = 0 });
        await branch.Commit();

        Assert.Equal(
            [post],
            await memory.Recall()
                .Matching<Post>(each => each.AuthorId == post.AuthorId, each => each.LikeCount > 0)
                .ToListAsync()
        );
    }
}
