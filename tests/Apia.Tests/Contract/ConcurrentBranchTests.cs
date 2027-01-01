using Apia.Memory.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Query;
using Apia.Test.Shared;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Replycate;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class ConcurrentBranchTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsEveryEntity_WhenReadAtOnce(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(1, 600)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var plantingBranch = memory.NewBranch();
        foreach (var post in posts)
            await plantingBranch.Save(post);
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var branch = memory.NewBranch();

        Assert.Equal(
            posts,
            await Task.WhenAll(
                posts.Select(post =>
                    Task.Run(() =>
                        branch.Entities<Post>()
                            .Entity(post.PostId)
                            .Match(found => found, _ => throw new InvalidOperationException("NoSuch<Guid>"))
                    )
                )
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingEveryEntity_WhenReadAtOnceAndChangedSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(1, 600)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var plantingBranch = memory.NewBranch();
        foreach (var post in posts.Take(300))
            await plantingBranch.Save(post);
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var lateBranch = memory.NewBranch();
        await Task.WhenAll(
            posts.Select(post => Task.Run(() =>
                lateBranch.Entities<Post>()
                    .Entity(post.PostId)
            ))
        );
        var overtakingBranch = memory.NewBranch();
        foreach (var post in posts)
            await overtakingBranch.Save(post with { Content = "overtaken" });
        await AssertBranch.Commits(() => overtakingBranch.Commit());
        await lateBranch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "late", 0, DateTime.UnixEpoch));

        Assert.Equal(
            posts.Select(post => post.PostId)
                .Order(),
            await lateBranch.Commit()
                .Match(
                    _ => Array.Empty<Guid>(),
                    stale =>
                        stale.Changes
                            .Select(changed => changed.Id)
                            .Order()
                            .ToArray()
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_WritesEveryEntity_WhenSavedAndReadAtOnce(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(1, 600)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var branch = memory.NewBranch();
        await Task.WhenAll(
            posts.Select(post =>
                Task.Run(async () =>
                {
                    await branch.Save(post);
                    await branch.Entities<Post>()
                        .Entity(post.PostId);
                })
            )
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            posts.Count,
            await memory.Entities<Post>()
                .All()
                .CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_StreamsEveryEntity_WhenTheBranchSavesMeanwhile(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .NewBranch();
        var count = 0;
        foreach (var index in Enumerable.Range(1, 50))
            await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch));
        await foreach (var post in
            branch.Entities<Post>()
                .All()
        )
        {
            count++;
            await branch.Save(post with { PostId = Guid.NewGuid() });
            await branch.Entities<Post>()
                .Entity(post.PostId);
        }

        Assert.Equal(50, count);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_RemovesEveryEntity_WhenDeletedAtOnce(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(1, 600)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var plantingBranch = memory.NewBranch();
        foreach (var post in posts)
            await plantingBranch.Save(post);
        await AssertBranch.Commits(() => plantingBranch.Commit());
        var branch = memory.NewBranch();
        await Task.WhenAll(
            posts.Select(post => Task.Run(() => branch.Delete<Post>(post.PostId)))
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Empty(
            await memory.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_WritesEveryBlob_WhenSavedAtOnce(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.NewBranch();
        await Task.WhenAll(
            Enumerable.Range(1, 100)
                .Select(index =>
                    Task.Run(() =>
                        branch.SaveBlob(
                            new Poster(Guid.NewGuid(), $"poster-{index}"),
                            new MemoryStream([1, 2, 3])
                        )
                    )
                )
        );
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            100,
            await memory.Entities<IBlob<Poster>>()
                .All()
                .CountAsync()
        );
    }
}
