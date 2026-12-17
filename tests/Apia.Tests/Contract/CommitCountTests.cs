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

/// <summary>The count of the commits that have written an entity: raised once by each commit that writes it, and standing through every other commit.</summary>
public sealed class CommitCountTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_CountsEachCommitThatWroteTheEntity(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = memories.Memory(
            new EmptyWarps(),
            [
                new CountedReadsNotingFeature(notedReads)
            ]
        );
        var post = AnyPost();
        await Commit(memory, branch => branch.Save(post));
        await Commit(memory, branch => branch.Save(post with { Content = "rewritten" }));
        await Commit(memory, branch => branch.Delete<Post>(post.PostId));

        Assert.Equal(
            3,
            await PostCount(notedReads[0])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_IsZero_BeforeTheFirstCommit(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        await memories.Memory(
            new EmptyWarps(),
            [
                new CountedReadsNotingFeature(notedReads)
            ]
        ).Entities<Post>()
            .Entity(Guid.NewGuid());

        Assert.Equal(
            0,
            await PostCount(notedReads[0])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_StandsStill_WhenACommitWritesNothing(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = memories.Memory(
            new EmptyWarps(),
            [
                new CountedReadsNotingFeature(notedReads)
            ]
        );
        var post = AnyPost();
        await Commit(memory, branch => branch.Save(post));
        await Commit(
            memory,
            branch =>
                branch.Entities<Post>()
                    .Entity(post.PostId)
        );

        Assert.Equal(
            1,
            await PostCount(notedReads[0])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_StandsStill_WhenACommitWritesAnotherEntity(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = memories.Memory(
            new EmptyWarps(),
            [
                new CountedReadsNotingFeature(notedReads)
            ]
        );
        await Commit(memory, branch => branch.Save(AnyPost()));
        await Commit(
            memory,
            branch =>
                branch.Save(
                    new User(Guid.NewGuid(), "Ralph")
                )
        );

        Assert.Equal(
            1,
            await PostCount(notedReads[0])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_StandsStill_WhenTheCommitIsStale(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = memories.Memory(
            new EmptyWarps(),
            [
                new CountedReadsNotingFeature(notedReads)
            ]
        );
        var post = AnyPost();
        await Commit(memory, branch => branch.Save(post));
        var staleBranch = memory.NewBranch();
        await staleBranch.Entities<Post>()
            .Entity(post.PostId);
        await Commit(memory, branch => branch.Save(post with { Content = "overtaken" }));
        await staleBranch.Save(post with { Content = "stale" });
        await staleBranch.Commit();

        Assert.Equal(
            2,
            await PostCount(notedReads[0])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Count_CountsEveryCommit_WhenCommitsRaceToWriteTheEntity(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = memories.Memory(
            new EmptyWarps(),
            [
                new CountedReadsNotingFeature(notedReads)
            ]
        );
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
            await PostCount(notedReads[0])
        );
    }

    private const int RACING_BRANCHES = 8;

    /// <summary>A post of nobody in particular.</summary>
    private static Post AnyPost() => new(Guid.NewGuid(), Guid.NewGuid(), "a post", 0, DateTime.UnixEpoch);

    /// <summary>The step taken on a fresh branch of the memory, committed.</summary>
    private static async Task Commit(IMemory memory, Func<IBranch, Task> step)
    {
        var branch = memory.NewBranch();
        await step(branch);
        await branch.Commit();
    }

    /// <summary>The commit count of posts the reads give.</summary>
    private static Task<long> PostCount(ICountedReads reads) => reads.Answer<Post, long>((count, _) => Task.FromResult(count));
}
