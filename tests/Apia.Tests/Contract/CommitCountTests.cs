using Apia.Memory.Branch;
using Apia.Test.Shared;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Planting;
using Xunit;
using Apia.Memory.Branch.Counts;

namespace Apia.Tests.Contract;

public sealed class CommitCountTests
{
    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Count_CountsEachCommitThatWroteTheEntity(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = new SeldomWrittenPostMemory(
            memories,
            new CountedReadsNotingFeature(notedReads)
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "a post", 0, DateTime.UnixEpoch);
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post)));
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post with { Content = "rewritten" })));
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Post>(post.PostId)));

        Assert.Equal(
            3,
            await new EntityCommitCount<Post>(notedReads[0])
                .Number()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Count_IsZero_BeforeTheFirstCommit(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        await new SeldomWrittenPostMemory(
            memories,
            new CountedReadsNotingFeature(notedReads)
        ).Entities<Post>()
            .Entity(Guid.NewGuid());

        Assert.Equal(
            0,
            await new EntityCommitCount<Post>(notedReads[0])
                .Number()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Count_StandsStill_WhenACommitWritesNothing(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = new SeldomWrittenPostMemory(
            memories,
            new CountedReadsNotingFeature(notedReads)
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "a post", 0, DateTime.UnixEpoch);
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post)));
        await AssertMemory.Commits(() =>
            memory.Commit(
                branch =>
                    branch.Entities<Post>()
                        .Entity(post.PostId)
            )
        );

        Assert.Equal(
            1,
            await new EntityCommitCount<Post>(notedReads[0])
                .Number()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Count_StandsStill_WhenACommitWritesAnotherEntity(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = new SeldomWrittenPostMemory(
            memories,
            new CountedReadsNotingFeature(notedReads)
        );
        await new AnyPost()
            .Plant(memory);
        await AssertMemory.Commits(() =>
            memory.Commit(
                branch =>
                    branch.Save(new User(Guid.NewGuid(), "Ralph"))
            )
        );

        Assert.Equal(
            1,
            await new EntityCommitCount<Post>(notedReads[0])
                .Number()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Count_StandsStill_WhenACommitWritesAnEntityThatIsNotSeldomWritten(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        await AssertMemory.Commits(() =>
            new SeldomWrittenPostMemory(
                memories,
                new CountedReadsNotingFeature(notedReads)
            ).Commit(
                branch =>
                    branch.Save(new User(Guid.NewGuid(), "Ralph"))
            )
        );

        Assert.Equal(
            0,
            await new EntityCommitCount<User>(notedReads[0])
                .Number()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Count_StandsStill_WhenTheCommitIsStale(IFreshMemories memories)
    {
        var notedReads = new List<ICountedReads>();
        var memory = new SeldomWrittenPostMemory(
            memories,
            new CountedReadsNotingFeature(notedReads)
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "a post", 0, DateTime.UnixEpoch);
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post)));
        var staleBranch = memory.NewBranch();
        await staleBranch.Entities<Post>()
            .Entity(post.PostId);
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post with { Content = "overtaken" })));
        await staleBranch.Save(post with { Content = "stale" });
        _ = await staleBranch.Commit();

        Assert.Equal(
            2,
            await new EntityCommitCount<Post>(notedReads[0])
                .Number()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Count_CountsEveryCommit_WhenCommitsRaceToWriteTheEntity(IFreshMemories memories)
    {
        const int RACING_BRANCHES = 8;
        var notedReads = new List<ICountedReads>();
        var memory = new SeldomWrittenPostMemory(
            memories,
            new CountedReadsNotingFeature(notedReads)
        );
        var racingBranches = Enumerable.Range(0, RACING_BRANCHES)
            .Select(_ =>
                memory.NewBranch()
            ).ToList();
        foreach (var branch in racingBranches)
            await new AnyPost()
                .Stage(branch);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var scheduledCommits = racingBranches
            .Select(branch => Task.Run(async () =>
            {
                await release.Task;
                return await branch.Commit();
            })).ToList();
        release.SetResult();
        await Task.WhenAll(scheduledCommits);

        Assert.Equal(
            RACING_BRANCHES,
            await new EntityCommitCount<Post>(notedReads[0])
                .Number()
        );
    }
}
