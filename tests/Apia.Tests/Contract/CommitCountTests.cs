using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Xunit;
using Apia.Memory.Branch.Counts;

namespace Apia.Tests.Contract;

/// <summary>
/// The commit count of a seldom written entity: raised once by each commit that writes it, and standing through every
/// other commit.
/// </summary>
public sealed class CommitCountTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_CountsEachCommitThatWroteTheEntity(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = SeldomWrittenPostMemory(memories, notedReads);
        var post = AnyPost();
        await memory.Commit(branch => branch.Save(post));
        await memory.Commit(branch => branch.Save(post with { Content = "rewritten" }));
        await memory.Commit(branch => branch.Delete<Post>(post.PostId));

        Assert.Equal(
            3,
            await CommitCount<Post>(notedReads[0])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_IsZero_BeforeTheFirstCommit(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        await SeldomWrittenPostMemory(memories, notedReads)
            .Entities<Post>()
            .Entity(Guid.NewGuid());

        Assert.Equal(
            0,
            await CommitCount<Post>(notedReads[0])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_StandsStill_WhenACommitWritesNothing(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = SeldomWrittenPostMemory(memories, notedReads);
        var post = AnyPost();
        await memory.Commit(branch => branch.Save(post));
        await memory.Commit(
            branch =>
                branch.Entities<Post>()
                    .Entity(post.PostId)
        );

        Assert.Equal(
            1,
            await CommitCount<Post>(notedReads[0])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_StandsStill_WhenACommitWritesAnotherEntity(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = SeldomWrittenPostMemory(memories, notedReads);
        await memory.Commit(branch => branch.Save(AnyPost()));
        await memory.Commit(
            branch =>
                branch.Save(
                    new User(Guid.NewGuid(), "Ralph")
                )
        );

        Assert.Equal(
            1,
            await CommitCount<Post>(notedReads[0])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_StandsStill_WhenACommitWritesAnEntityThatIsNotSeldomWritten(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        await SeldomWrittenPostMemory(memories, notedReads)
            .Commit(
                branch =>
                    branch.Save(
                        new User(Guid.NewGuid(), "Ralph")
                    )
            );

        Assert.Equal(
            0,
            await CommitCount<User>(notedReads[0])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_StandsStill_WhenTheCommitIsStale(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = SeldomWrittenPostMemory(memories, notedReads);
        var post = AnyPost();
        await memory.Commit(branch => branch.Save(post));
        var staleBranch = memory.NewBranch();
        await staleBranch.Entities<Post>()
            .Entity(post.PostId);
        await memory.Commit(branch => branch.Save(post with { Content = "overtaken" }));
        await staleBranch.Save(post with { Content = "stale" });
        await staleBranch.Commit();

        Assert.Equal(
            2,
            await CommitCount<Post>(notedReads[0])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_CountsEveryCommit_WhenCommitsRaceToWriteTheEntity(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = SeldomWrittenPostMemory(memories, notedReads);
        var racingBranches = Enumerable.Range(0, RACING_BRANCHES)
            .Select(_ =>
                memory.NewBranch()
            ).ToList();
        foreach (var branch in racingBranches)
            await branch.Save(AnyPost());
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        // Held in a variable: the commits have to be scheduled and waiting
        // before the gate opens, or they start one after another and never race at all.
        var commits = racingBranches
            .Select(branch => Task.Run(async () =>
            {
                await release.Task;
                return await branch.Commit();
            })).ToList();
        release.SetResult();
        await Task.WhenAll(commits);

        Assert.Equal(
            RACING_BRANCHES,
            await CommitCount<Post>(notedReads[0])
        );
    }

    private const int RACING_BRANCHES = 8;

    /// <summary>A post of nobody in particular.</summary>
    private static Post AnyPost() => new(Guid.NewGuid(), Guid.NewGuid(), "a post", 0, DateTime.UnixEpoch);

    /// <summary>A fresh memory whose posts are seldom written, noting the counted reads of their stores in the list.</summary>
    private static IMemory SeldomWrittenPostMemory(IFreshMemories memories, List<ICountedReads> notedReads) =>
        memories.Memory(
            new EmptyWarps(),
            [
                new SeldomWrittenFeature(),
                new CountedReadsNotingFeature(notedReads)
            ]
        );

    /// <summary>The commit count of the entity the reads give.</summary>
    private static async Task<long> CommitCount<T>(ICountedReads reads)
    {
        var counts = new List<long>();
        await foreach (var _ in
            reads.Entities<T>((count, _) =>
            {
                counts.Add(count);
                return AsyncEnumerable.Empty<T>();
            })
        ) { }
        return counts.Single();
    }
}
