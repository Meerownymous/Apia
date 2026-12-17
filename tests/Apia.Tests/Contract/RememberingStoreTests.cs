using Apia.Memory.Blueprint;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class RememberingStoreTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task All_AsksTheInnerStoreOnce_WhenReadManyTimes(IFreshMemories memories)
    {
        var allReads = new List<Type>();
        var memory = SeldomWrittenPostMemory(
            memories,
            new AllReadNotingFeature(allReads)
        );
        await memory.Commit(branch => branch.Save(AnyPost()));
        allReads.Clear();
        foreach (var _ in Enumerable.Range(0, 3))
            await AllPosts(memory);

        Assert.Single(allReads);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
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
            await AllPosts(firstMemory);
        await AllPosts(
            memories.Memory(new EmptyWarps(), postFeatures)
        );

        Assert.Equal(2, allReads.Count);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task All_AsksTheInnerStoreAgain_AfterACommitWroteAnotherPost(IFreshMemories memories)
    {
        var allReads = new List<Type>();
        var memory = SeldomWrittenPostMemory(
            memories,
            new AllReadNotingFeature(allReads)
        );
        await memory.Commit(branch => branch.Save(AnyPost()));
        allReads.Clear();
        await AllPosts(memory);
        await memory.Commit(branch => branch.Save(AnyPost()));
        await AllPosts(memory);

        Assert.Equal(2, allReads.Count);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task All_AsksTheInnerStoreOnce_AfterACommitWroteAUser(IFreshMemories memories)
    {
        var allReads = new List<Type>();
        var memory = SeldomWrittenPostMemory(
            memories,
            new AllReadNotingFeature(allReads)
        );
        await memory.Commit(branch => branch.Save(AnyPost()));
        allReads.Clear();
        await AllPosts(memory);
        await memory.Commit(
            branch =>
                branch.Save(
                    new User(Guid.NewGuid(), "Ralph")
                )
        );
        await AllPosts(memory);

        Assert.Single(allReads);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task All_HoldsTheRewrittenEntity_AfterACommitRewroteIt(IFreshMemories memories)
    {
        var memory = SeldomWrittenPostMemory(
            memories,
            new AllReadNotingFeature([])
        );
        var post = AnyPost();
        await memory.Commit(branch => branch.Save(post));
        await AllPosts(memory);
        await memory.Commit(branch => branch.Save(post with { Content = "rewritten" }));

        Assert.Equal(
            "rewritten",
            (await AllPosts(memory))
                .Single(stored => stored.PostId == post.PostId)
                .Content
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entity_AsksTheInnerStoreEachTime_WhenReadManyTimes(IFreshMemories memories)
    {
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        var memory = SeldomWrittenPostMemory(
            memories,
            new IdNotingFeature(askedIds)
        );
        var post = AnyPost();
        await memory.Commit(branch => branch.Save(post));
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task All_HoldsTheSavedEntity_AfterACommitSavedIt(IFreshMemories memories)
    {
        var memory = SeldomWrittenPostMemory(
            memories,
            new AllReadNotingFeature([])
        );
        await memory.Commit(branch => branch.Save(AnyPost()));
        await memory.Entities<Post>()
            .All()
            .ToListAsync();
        var post = AnyPost();
        await memory.Commit(branch => branch.Save(post));

        Assert.Contains(
            await memory.Entities<Post>()
                .All()
                .ToListAsync(),
            stored => stored.PostId == post.PostId
        );
    }

    /// <summary>A fresh memory whose posts are seldom written, the reads of the inner store noted by the feature.</summary>
    private static IMemory SeldomWrittenPostMemory(IFreshMemories memories, IFeature notingFeature) =>
        memories.Memory(
            new EmptyWarps(),
            [
                notingFeature,
                new SeldomWrittenFeature()
            ]
        );

    /// <summary>All posts the memory reads, to their end.</summary>
    private static Task<List<Post>> AllPosts(IMemory memory) =>
        memory.Entities<Post>()
            .All()
            .ToListAsync()
            .AsTask();

    /// <summary>A post of nobody in particular.</summary>
    private static Post AnyPost() => new(Guid.NewGuid(), Guid.NewGuid(), "a post", 0, DateTime.UnixEpoch);
}
