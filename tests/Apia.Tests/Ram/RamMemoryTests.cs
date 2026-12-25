using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Seeding;
using Apia.Tests.Storing;
using Apia.Ram;
using Xunit;

namespace Apia.Tests.Ram;

public sealed class RamMemoryTests
{
    [Fact]
    public async Task Entities_Entity_ReturnsTheEntity_WhileAnAddedStoreReads()
    {
        var gate = new TaskCompletionSource();
        var memory = new FreshRamMemories()
            .Memory(
                new EmptyWarps(),
                new GatedStore<Post>(
                    gate.Task,
                    new RamStore<Post>(
                        new IdVerifyingIdentity<Post>(new ExampleIdentities()),
                        new RamWritingChangeSet()
                    )
                )
            );
        var user = new User(Guid.NewGuid(), "Ada");
        var branch = memory.NewBranch();
        await branch.Save(user);
        await branch.Commit();
        var postReading = memory.Entities<Post>()
            .Entity(Guid.NewGuid());
        try
        {
            Assert.Equal(
                user,
                (
                    await memory.Entities<User>()
                        .Entity(user.UserId)
                        .WaitAsync(
                            TimeSpan.FromSeconds(5)
                        )
                ).Value
            );
        }
        finally
        {
            gate.SetResult();
            await postReading;
        }
    }

    [Fact]
    public async Task Entities_Matching_ReturnsWholeCommits_WhereManyWentByUnread()
    {
        var memory = new RamMemory(
            new EntityBlueprint<Post>(
                post => post.PostId,
                new EntityIndexes<Post>(post => post.AuthorId)
            )
        );
        var authorId = Guid.NewGuid();
        var committing = Task.Run(async () =>
        {
            foreach (var _ in Enumerable.Range(0, 20_000))
                await new PostPair(authorId)
                    .Plant(memory);
        });
        var partialCounts = new List<int>();
        while (!committing.IsCompleted)
        {
            // This is long enough for the store to forget what it sorted for the last stream.
            await Task.Delay(20);
            var count = await memory.Entities<Post>()
                .Matching(post => post.AuthorId == authorId)
                .CountAsync();
            if (count % 2 != 0)
                partialCounts.Add(count);
        }
        await committing;

        Assert.Empty(partialCounts);
    }

    [Fact]
    public async Task Entities_All_ReturnsTheSavedText_AfterSeveralStreamsOfTheStateBefore()
    {
        var memory = new RamMemory(
            new EntityBlueprint<User>(user => user.UserId)
        );
        var user = new User(Guid.NewGuid(), "Ada");
        await new Seed<User>(user)
            .Plant(memory);
        foreach (var _ in Enumerable.Range(0, 3))
            await memory.Entities<User>()
                .All()
                .CountAsync();
        await new Seed<User>(user with { Username = "Grace" })
            .Plant(memory);

        Assert.Equal(
            ["Grace"],
            await memory.Entities<User>()
                .All()
                .Select(stored => stored.Username)
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Entities_All_ReturnsEveryEntity_WhereManyCommitsWentByUnread()
    {
        var memory = new RamMemory(
            new EntityBlueprint<Post>(post => post.PostId)
        );
        foreach (var _ in Enumerable.Range(0, 3_000))
            await new PostPair(
                Guid.NewGuid()
            ).Plant(memory);

        Assert.Equal(
            6_000,
            await memory.Entities<Post>()
                .All()
                .CountAsync()
        );
    }
}
