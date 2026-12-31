using Apia.Memory.Branch.Commit;
using Apia.Query;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class ChangedEntitiesTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task All_HoldsEverySavedAndDeletedEntity_InABranch(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var stored = new User(Guid.NewGuid(), "stored");
        await new Seeds<User>(stored)
            .Plant(memory);
        var branch = memory.NewBranch();
        var post = new Post(Guid.NewGuid(), stored.UserId, "staged", 0, DateTime.UnixEpoch);
        await branch.Save(post);
        await branch.Delete<User>(stored.UserId);

        Assert.Equivalent(
            new[] { new Changed(typeof(Post), post.PostId), new Changed(typeof(User), stored.UserId) },
            await branch.Recall()
                .Entities<Changed>()
                .All()
                .ToListAsync(),
            strict: true
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task All_IsEmpty_InTheRecallOfAMemory(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        await new Seeds<User>(new User(Guid.NewGuid(), "stored"))
            .Plant(memory);

        Assert.Empty(
            await memory.Recall()
                .Entities<Changed>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Matching_HoldsTheChangesOfAnEntity(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .NewBranch();
        var user = new User(Guid.NewGuid(), "staged");
        await branch.Save(user);
        await branch.Save(new Post(Guid.NewGuid(), user.UserId, "staged", 0, DateTime.UnixEpoch));

        Assert.Equal(
            new Changed(typeof(User), user.UserId),
            await branch.Recall()
                .Entities<Changed>()
                .Matching(change => change.Entity == typeof(User))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entity_IsNotFound_WhenNothingChanged(IFreshMemories memories) =>
        Assert.True(
            await memories.Memory(new EmptyWarps())
                .NewBranch()
                .Recall()
                .Entities<Changed>()
                .Entity(Guid.NewGuid())
                .Match(_ => false, _ => true)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entity_IsTheChangeWithTheId(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .NewBranch();
        var user = new User(Guid.NewGuid(), "staged");
        await branch.Save(new User(Guid.NewGuid(), "another"));
        await branch.Save(user);

        Assert.True(
            await branch.Recall()
                .Entities<Changed>()
                .Entity(user.UserId)
                .Match(change => change.Id == user.UserId, _ => false)
        );
    }
}
