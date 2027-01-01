using Apia.Memory.Blueprint;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Test.Shared;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Planting;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class RememberingStoreTests
{
    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task All_AsksTheInnerStoreOnce_WhenReadManyTimes(IFreshMemories memories)
    {
        var allReads = new List<Type>();
        var memory = new SeldomWrittenPostMemory(
            memories,
            new AllReadNotingFeature(allReads)
        );
        await new AnyPost()
            .Plant(memory);
        allReads.Clear();
        foreach (var _ in Enumerable.Range(0, 3))
            await memory.Entities<Post>()
                .All()
                .ToListAsync();

        Assert.Single(allReads);
    }

    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task All_AsksTheInnerStoreAgain_InAnotherMemoryWithTheSameFeatures(IFreshMemories memories)
    {
        var allReads = new List<Type>();
        IFeature[] postFeatures =
        [
            new AllReadNotingFeature(allReads),
            new SeldomWrittenFeature()
        ];
        var firstMemory = memories.Memory(new EmptyWarps(), postFeatures);
        foreach (var _ in Enumerable.Range(0, 2))
            await firstMemory.Entities<Post>()
                .All()
                .ToListAsync();
        await memories.Memory(new EmptyWarps(), postFeatures)
            .Entities<Post>()
            .All()
            .ToListAsync();

        Assert.Equal(2, allReads.Count);
    }

    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task All_AsksTheInnerStoreAgain_AfterACommitWroteAnotherPost(IFreshMemories memories)
    {
        var allReads = new List<Type>();
        var memory = new SeldomWrittenPostMemory(
            memories,
            new AllReadNotingFeature(allReads)
        );
        await new AnyPost()
            .Plant(memory);
        allReads.Clear();
        await memory.Entities<Post>()
            .All()
            .ToListAsync();
        await new AnyPost()
            .Plant(memory);
        await memory.Entities<Post>()
            .All()
            .ToListAsync();

        Assert.Equal(2, allReads.Count);
    }

    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task All_AsksTheInnerStoreOnce_AfterACommitWroteAUser(IFreshMemories memories)
    {
        var allReads = new List<Type>();
        var memory = new SeldomWrittenPostMemory(
            memories,
            new AllReadNotingFeature(allReads)
        );
        await new AnyPost()
            .Plant(memory);
        allReads.Clear();
        await memory.Entities<Post>()
            .All()
            .ToListAsync();
        await AssertMemory.Commits(() =>
            memory.Commit(
                branch =>
                    branch.Save(new User(Guid.NewGuid(), "Ralph"))
            )
        );
        await memory.Entities<Post>()
            .All()
            .ToListAsync();

        Assert.Single(allReads);
    }

    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task All_HoldsTheRewrittenEntity_AfterACommitRewroteIt(IFreshMemories memories)
    {
        var memory = new SeldomWrittenPostMemory(
            memories,
            new AllReadNotingFeature([])
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "a post", 0, DateTime.UnixEpoch);
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post)));
        await memory.Entities<Post>()
            .All()
            .ToListAsync();
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post with { Content = "rewritten" })));

        Assert.Equal(
            "rewritten",
            (
                await memory.Entities<Post>()
                    .All()
                    .ToListAsync()
            ).Single(stored => stored.PostId == post.PostId)
                .Content
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task Entity_AsksTheInnerStoreEachTime_WhenReadManyTimes(IFreshMemories memories)
    {
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        var memory = new SeldomWrittenPostMemory(
            memories,
            new IdNotingFeature(askedIds)
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "a post", 0, DateTime.UnixEpoch);
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post)));
        askedIds.Clear();
        foreach (var _ in Enumerable.Range(0, 3))
            await memory.Entities<Post>()
                .Entity(post.PostId);

        Assert.Equal(
            3,
            askedIds.Count(ids => ids.Contains(post.PostId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FeaturelessMemoriesBundle))]
    [ClassData(typeof(UnwarpedFilteringMemoriesBundle))]
    public async Task All_HoldsTheSavedEntity_AfterACommitSavedIt(IFreshMemories memories)
    {
        var memory = new SeldomWrittenPostMemory(
            memories,
            new AllReadNotingFeature([])
        );
        await new AnyPost()
            .Plant(memory);
        await memory.Entities<Post>()
            .All()
            .ToListAsync();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "a post", 0, DateTime.UnixEpoch);
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post)));

        Assert.Contains(
            await memory.Entities<Post>()
                .All()
                .ToListAsync(),
            stored => stored.PostId == post.PostId
        );
    }
}
