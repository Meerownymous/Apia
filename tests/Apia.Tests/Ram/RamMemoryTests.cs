using Apia.Identity;
using Apia.Indexes;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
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
                await CommitPair(memory, authorId);
        });
        var partialCounts = new List<int>();
        while (!committing.IsCompleted)
        {
            // Long enough for the store to forget what it sorted for the stream before.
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
        await CommitUser(memory, user);
        foreach (var _ in Enumerable.Range(0, 3))
            await memory.Entities<User>()
                .All()
                .CountAsync();
        await CommitUser(memory, user with { Username = "Grace" });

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
            await CommitPair(
                memory,
                Guid.NewGuid()
            );

        Assert.Equal(
            6_000,
            await memory.Entities<Post>()
                .All()
                .CountAsync()
        );
    }

    /// <summary>Commits two posts of the author at once.</summary>
    private static async Task CommitPair(IMemory memory, Guid authorId)
    {
        var branch = memory.NewBranch();
        await branch.Save(
            new Post(Guid.NewGuid(), authorId, "first", 0, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), authorId, "second", 0, DateTime.UnixEpoch)
        );
        await branch.Commit();
    }

    private static async Task CommitUser(IMemory memory, User user)
    {
        var branch = memory.NewBranch();
        await branch.Save(user);
        await branch.Commit();
    }
}
