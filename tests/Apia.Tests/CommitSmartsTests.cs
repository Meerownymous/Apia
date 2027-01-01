using Apia.Test.Shared;
using Apia.Test.Shared.Planting;
using Apia.Tests.Planting;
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
            await AssertMemory.Finds(() =>
                memory.Entities<Post>()
                    .Entity(post.PostId)
            )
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
        await new PlantableEntity<Post>(post)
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
        await new PlantableEntity<Post>(post)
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
    public async Task CommitOr_WritesWhatTheWorkSaves()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UnixEpoch);
        _ = await memory.CommitOr(branch => branch.Save(post), "overtaken");

        Assert.Equal(
            post,
            await AssertMemory.Finds(() =>
                memory.Entities<Post>()
                    .Entity(post.PostId)
            )
        );
    }

    [Fact]
    public async Task CommitOr_GivesTheResultOfTheWork()
    {
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UnixEpoch);

        Assert.Equal(
            "stored",
            await new RamMemory(new ExampleBlueprint())
                .CommitOr(
                    async branch =>
                    {
                        await branch.Save(post);
                        return post;
                    },
                    "overtaken"
                ).Match(storedPost => storedPost.Content, answer => answer)
        );
    }

    [Fact]
    public async Task CommitOr_GivesTheAnswer_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);

        Assert.Equal(
            "overtaken",
            await memory.CommitOr(
                new OutrunPost(memory, post)
                    .Stage,
                "overtaken"
            ).Match(_ => "written", answer => answer)
        );
    }

    [Fact]
    public async Task CommitOr_GivesTheAnswerForAResult_WhereAnEntityChangedMeanwhile()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);

        Assert.Equal(
            "overtaken",
            await memory.CommitOr(
                async branch =>
                {
                    await new OutrunPost(memory, post)
                        .Stage(branch);
                    return post;
                },
                "overtaken"
            ).Match(_ => "written", answer => answer)
        );
    }
}
