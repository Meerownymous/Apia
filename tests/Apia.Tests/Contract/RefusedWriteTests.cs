using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Storing;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>
/// A commit is all or nothing across the stores of its memory, an added store among them: when one store
/// refuses its write, every other store stands as it did, on every backend.
/// </summary>
public sealed class RefusedWriteTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_Throws_WhenAStoreRefusesItsWrite(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps(), new WriteRefusingStore<Comment>())
            .Branches()
            .Branch();
        await branch.Save(
            new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "refused", DateTime.UnixEpoch)
        );

        await Assert.ThrowsAsync<IOException>(() => branch.Commit());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenAnotherStoreRefusedTheCommit(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps(), new WriteRefusingStore<Comment>());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "written first", 0, DateTime.UnixEpoch);
        var branch = memory.Branches()
            .Branch();
        await branch.Save(post);
        await branch.Save(
            new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "refused", DateTime.UnixEpoch)
        );
        try { await branch.Commit(); } catch (IOException) { }

        Assert.True(
            await memory.Entity<Post>(post.PostId)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_StreamsNothing_WhenAnotherStoreRefusedTheCommit(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps(), new WriteRefusingStore<Comment>());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "written second", 0, DateTime.UnixEpoch)
        );
        await branch.Save(
            new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "refused", DateTime.UnixEpoch)
        );
        try { await branch.Commit(); } catch (IOException) { }

        Assert.Empty(
            await memory.All<User>()
                .ToListAsync()
        );
    }
}
