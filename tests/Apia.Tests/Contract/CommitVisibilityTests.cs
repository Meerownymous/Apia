using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>
/// What a read of one memory can see while a commit of that memory is running. Concurrent by nature: a
/// reader runs beside a commit over two entity types and looks often enough to fall between its
/// writes, over enough rounds that a backend making one type visible before the other cannot stay
/// green by luck.
/// </summary>
public sealed class CommitVisibilityTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Vault_Entity_NeverShowsOneTypeOfACommit_WhileAnotherIsStillUnchanged(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyOverrides());
        var userId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        var seeding = memory.Branches().Branch();
        await seeding.Save(new User(userId, "seeded"));
        await seeding.Save(new Post(postId, userId, "seeded", 0, DateTime.UnixEpoch));
        await seeding.Commit();
        var inverted = new List<bool>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var written = $"round-{round}";
            var writing = memory.Branches().Branch();
            await writing.Save(new User(userId, written));
            await writing.Save(new Post(postId, userId, written, round, DateTime.UnixEpoch));
            var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Both sides are scheduled and waiting before the gate opens, so the reader runs beside
            // the commit.
            var committing = Task.Run(async () =>
            {
                await released.Task;
                return await writing.Commit();
            });
            var reading = Task.Run(async () =>
            {
                await released.Task;
                var seen = false;
                foreach (var look in Enumerable.Range(0, 100))
                    // The user is read first, so finding it written means the commit it belongs to has
                    // gone out. The post, read after that, can only still be unchanged where a commit
                    // became visible one entity type at a time.
                    seen |= (await memory.Recall().Vault<User>().Entity(userId))
                                .Match(found => found.Username == written, _ => false)
                            && (await memory.Recall().Vault<Post>().Entity(postId))
                                .Match(found => found.Content != written, _ => true);
                return seen;
            });
            released.SetResult();
            await committing;
            inverted.Add(await reading);
        }

        Assert.DoesNotContain(true, inverted);
    }
}
