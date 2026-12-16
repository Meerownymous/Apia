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
    public async Task Entity_AsksTheInnerStoreOnce_WhenReadManyTimes(IFreshMemories memories)
    {
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        var memory = RememberingMemory(memories, askedIds);
        var post = AnyPost();
        await Commit(memory, branch => branch.Save(post));
        askedIds.Clear();
        foreach (var _ in Enumerable.Range(0, 3))
            await memory.Entities<Post>()
                .Entity(post.PostId);

        Assert.Equal(
            1,
            AskCount(askedIds, post.PostId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entity_AsksTheInnerStoreAgain_InAnotherMemoryOfTheSameFeature(IFreshMemories memories)
    {
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        IFeature[] postFeatures =
        [
            new IdNotingFeature(askedIds),
            new SeldomWrittenFeature()
        ];
        var id = Guid.NewGuid();
        var firstMemory = memories.Memory(new EmptyWarps(), postFeatures);
        foreach (var _ in Enumerable.Range(0, 2))
            await firstMemory.Entities<Post>()
                .Entity(id);
        await memories.Memory(new EmptyWarps(), postFeatures)
            .Entities<Post>()
            .Entity(id);

        Assert.Equal(
            2,
            AskCount(askedIds, id)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entity_AsksTheInnerStoreAgain_AfterACommitWroteAnotherPost(IFreshMemories memories)
    {
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        var memory = RememberingMemory(memories, askedIds);
        var post = AnyPost();
        await Commit(memory, branch => branch.Save(post));
        askedIds.Clear();
        await memory.Entities<Post>()
            .Entity(post.PostId);
        await Commit(memory, branch => branch.Save(AnyPost()));
        await memory.Entities<Post>()
            .Entity(post.PostId);

        Assert.Equal(
            2,
            AskCount(askedIds, post.PostId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entity_AsksTheInnerStoreOnce_AfterACommitWroteAUser(IFreshMemories memories)
    {
        var askedIds = new List<IReadOnlyCollection<Guid>>();
        var memory = RememberingMemory(memories, askedIds);
        var post = AnyPost();
        await Commit(memory, branch => branch.Save(post));
        askedIds.Clear();
        await memory.Entities<Post>()
            .Entity(post.PostId);
        await Commit(
            memory,
            branch =>
                branch.Save(
                    new User(Guid.NewGuid(), "Ralph")
                )
        );
        await memory.Entities<Post>()
            .Entity(post.PostId);

        Assert.Equal(
            1,
            AskCount(askedIds, post.PostId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entity_IsTheRewrittenEntity_AfterACommitRewroteIt(IFreshMemories memories)
    {
        var memory = RememberingMemory(memories, []);
        var post = AnyPost();
        await Commit(memory, branch => branch.Save(post));
        await memory.Entities<Post>()
            .Entity(post.PostId);
        await Commit(memory, branch => branch.Save(post with { Content = "rewritten" }));

        Assert.Equal(
            "rewritten",
            await memory.Entities<Post>()
                .Entity(post.PostId)
                .Match(found => found.Content, _ => "not found")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entity_IsFound_AfterACommitSavedItUnderAnIdReadAsAbsent(IFreshMemories memories)
    {
        var memory = RememberingMemory(memories, []);
        var post = AnyPost();
        await memory.Entities<Post>()
            .Entity(post.PostId);
        await Commit(memory, branch => branch.Save(post));

        Assert.Equal(
            post.Content,
            await memory.Entities<Post>()
                .Entity(post.PostId)
                .Match(found => found.Content, _ => "not found")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task All_HoldsTheSavedEntity_AfterACommitSavedIt(IFreshMemories memories)
    {
        var memory = RememberingMemory(memories, []);
        await Commit(memory, branch => branch.Save(AnyPost()));
        await memory.Entities<Post>()
            .All()
            .ToListAsync();
        var post = AnyPost();
        await Commit(memory, branch => branch.Save(post));

        Assert.Contains(
            await memory.Entities<Post>()
                .All()
                .ToListAsync(),
            stored => stored.PostId == post.PostId
        );
    }

    /// <summary>A fresh memory whose posts are seldom written, noting each question to the inner store.</summary>
    private static IMemory RememberingMemory(IFreshMemories memories, List<IReadOnlyCollection<Guid>> askedIds) =>
        memories.Memory(
            new EmptyWarps(),
            [
                new IdNotingFeature(askedIds),
                new SeldomWrittenFeature()
            ]
        );

    /// <summary>The number of questions among the given ones that asked for the id.</summary>
    private static int AskCount(IEnumerable<IReadOnlyCollection<Guid>> askedIds, Guid id) =>
        askedIds.Count(ids => ids.Contains(id));

    /// <summary>A post of nobody in particular.</summary>
    private static Post AnyPost() => new(Guid.NewGuid(), Guid.NewGuid(), "a post", 0, DateTime.UnixEpoch);

    /// <summary>The step taken on a fresh branch of the memory, committed.</summary>
    private static async Task Commit(IMemory memory, Func<IBranch, Task> step)
    {
        var branch = memory.NewBranch();
        await step(branch);
        await branch.Commit();
    }
}
