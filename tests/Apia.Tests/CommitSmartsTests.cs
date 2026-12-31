using Apia.Test.Shared.Seeding;
using Apia.Tests.Seeding;
using System.Data;
using Apia.Memory.Branch.Commit;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests;

public sealed class CommitSmartsTests
{
    [Fact]
    public async Task Commit_WritesWhatTheWorkSaves()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UnixEpoch);
        _ = await memory.Commit(branch => branch.Save(post));

        Assert.Equal(
            post,
            await memory.Entities<Post>()
                .EntityOrThrow(post.PostId)
        );
    }

    [Fact]
    public async Task Commit_GivesTheResultOfTheWork()
    {
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UnixEpoch);

        Assert.Equal(
            post,
            await new RamMemory(new ExampleBlueprint())
                .Commit(async branch =>
                {
                    await branch.Save(post);
                    return post;
                }).Match(
                    storedPost => storedPost,
                    stale => throw new InvalidOperationException(stale.ToString())
                )
        );
    }

    [Fact]
    public async Task Commit_AnswersStale_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);

        Assert.IsType<Stale>(
            (
                await memory.Commit(
                    new OutrunPost(memory, post)
                        .Stage
                )
            ).Value
        );
    }

    [Fact]
    public async Task Commit_AnswersStaleForAResult_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);

        Assert.IsType<Stale>(
            (await memory.Commit(async branch =>
            {
                await new OutrunPost(memory, post)
                    .Stage(branch);
                return post;
            })).Value
        );
    }

    [Fact]
    public async Task StaleAsConflict_AnswersConflict_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);

        Assert.True(
            await memory
                .Commit(async branch =>
                {
                    await new OutrunPost(memory, post)
                        .Stage(branch);
                    return post;
                }).StaleAsConflict()
                .Match(_ => false, conflict => true)
        );
    }

    [Fact]
    public async Task StaleAsConflict_KeepsTheResultOfACommit()
    {
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UnixEpoch);

        Assert.Equal(
            post,
            await new RamMemory(new ExampleBlueprint())
                .Commit(async branch =>
                {
                    await branch.Save(post);
                    return post;
                }).StaleAsConflict()
                .Match(
                    storedPost => storedPost,
                    conflict => throw new InvalidOperationException($"{conflict}")
                )
        );
    }

    [Fact]
    public async Task Commit_WritesNothing_WhereTheWorkThrows()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "refused", 0, DateTime.UnixEpoch);
        await Record.ExceptionAsync(() =>
            memory.Commit(async branch =>
            {
                await branch.Save(post);
                throw new InvalidOperationException("Refused by the work.");
            })
        );

        Assert.Empty(
            await memory.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }

    [Fact]
    public async Task CommitOrThrow_WritesWhatTheWorkSaves()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UnixEpoch);
        await memory.CommitOrThrow(branch => branch.Save(post));

        Assert.Equal(
            post,
            await memory.Entities<Post>()
                .EntityOrThrow(post.PostId)
        );
    }

    [Fact]
    public async Task CommitOrThrow_GivesTheResultOfTheWork()
    {
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UnixEpoch);

        Assert.Equal(
            post,
            await new RamMemory(new ExampleBlueprint())
                .CommitOrThrow(async branch =>
                {
                    await branch.Save(post);
                    return post;
                })
        );
    }

    [Fact]
    public async Task CommitOrThrow_Throws_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);

        await Assert.ThrowsAsync<DBConcurrencyException>(() =>
            memory.CommitOrThrow(
                new OutrunPost(memory, post)
                    .Stage
            )
        );
    }

    [Fact]
    public async Task CommitOrThrow_ThrowsForAResult_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);

        await Assert.ThrowsAsync<DBConcurrencyException>(() =>
            memory.CommitOrThrow(async branch =>
            {
                await new OutrunPost(memory, post)
                    .Stage(branch);
                return post;
            })
        );
    }
}
