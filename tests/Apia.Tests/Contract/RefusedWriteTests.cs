using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Storing;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>
/// A commit is all or nothing across the stores of its memory, a specialised store among them: when one store
/// refuses its write, every other store stands as it did, on every backend.
/// </summary>
public sealed class RefusedWriteTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_Throws_WhenAStoreRefusesItsWrite(ITheoryMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps(), new RefusingStore<Comment>())
            .Branches()
            .Branch();
        await branch.Save(
            new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "refused", DateTime.UnixEpoch)
        );

        await Assert.ThrowsAsync<IOException>(() => branch.Commit());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Entity_ReturnsNotFound_WhenAnotherStoreRefusedTheCommit(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps(), new RefusingStore<Comment>());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "written first", 0, DateTime.UnixEpoch);
        var branch = memory.Branches()
            .Branch();
        await branch.Save(post);
        await branch.Save(
            new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "refused", DateTime.UnixEpoch)
        );
        try { await branch.Commit(); } catch (IOException) { }

        Assert.True(
            await memory.Recall()
                .Vault<Post>()
                .Entity(post.PostId)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_All_StreamsNothing_WhenAnotherStoreRefusedTheCommit(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps(), new RefusingStore<Comment>());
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
            await memory.Recall()
                .Vault<User>()
                .All()
                .ToListAsync()
        );
    }
}
