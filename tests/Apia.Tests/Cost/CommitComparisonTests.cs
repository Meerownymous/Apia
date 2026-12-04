using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Apia.Memory;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Cost;

/// <summary>
/// What a commit's comparison costs the store it compares against. A commit used to ask the store for
/// one id after another, so a branch that had read fifty entities of a type made the store answer fifty
/// times — fifty parses of a file, fifty round trips to a database. The cost is counted in questions,
/// because a clock ticks differently on another machine and a question counts the same everywhere.
/// </summary>
public sealed class CommitComparisonTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public async Task Commit_AsksTheStoreOnce_HoweverManyIdsTheBranchRead(int read)
    {
        var asked = new List<IReadOnlyCollection<Guid>>();
        var identities = new ExampleIdentities();
        var overrides = new EmptyOverrides();
        var stores = new RecordedStores(new RamStores(identities), asked);
        var guard = new ProcessGuard(new SemaphoreSlim(1, 1));
        var queued = new QueuedStores(guard, stores);
        var memory = new ComposedMemory(
            new StoreVaults(queued),
            new StoreBranches(queued, identities, overrides, new QueuedCommitStep(guard, new StoreCommitStep(stores))),
            overrides);
        var posts = Enumerable.Range(0, read)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seeding = memory.Branch();
        foreach (var post in posts)
            await seeding.Save(post);
        await seeding.Commit();
        var branch = memory.Branch();
        foreach (var post in posts)
            await branch.Memory().Vault<Post>().Entity(post.PostId);
        await branch.Save(posts[0] with { Content = "rewritten" });
        asked.Clear();
        await branch.Commit();

        Assert.Single(asked);
    }
}
