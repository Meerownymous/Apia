using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Apia.Tests.Seeding;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>A query gives the same answer in a branch with its warp as without it.</summary>
public sealed class ChangedBranchWarpTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_CountsWhatTheBranchSaved_WithAWarp(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        await memory.CommitOrThrow(branch =>
            branch.Save(new Post(Guid.NewGuid(), author, "stored", 0, DateTime.UnixEpoch))
        );
        var branch = new WarpedMemory(
            new MemoryWideCountWarp(memory)
                .AsWarps(),
            memory
        ).NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), author, "staged", 0, DateTime.UnixEpoch));

        Assert.Equal(
            2,
            await branch.Recall()
                .Projection(new PostCountQuery(author))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_LeavesOutWhatTheBranchDeleted_WithAWarp(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var stored = new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UnixEpoch);
        await memory.CommitOrThrow(branch => branch.Save(stored));
        var branch = new WarpedMemory(
            new MemoryWideCountWarp(memory)
                .AsWarps(),
            memory
        ).NewBranch();
        await branch.Recall()
            .Projection(new PostCountQuery(stored.AuthorId));
        await branch.Delete<Post>(stored.PostId);

        Assert.Equal(
            0,
            await branch.Recall()
                .Projection(new PostCountQuery(stored.AuthorId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_StreamsStoredAndStagedEntities_WithAWarp(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var deleted = new Post(Guid.NewGuid(), Guid.NewGuid(), "deleted", 0, DateTime.UnixEpoch);
        await memory.CommitOrThrow(async branch =>
        {
            await branch.Save(deleted);
            await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "kept", 0, DateTime.UnixEpoch));
        });
        var branch = new WarpedMemory(
            new MemoryWidePostsWarp(memory)
                .AsWarps(),
            memory
        ).NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "staged", 0, DateTime.UnixEpoch));
        await branch.Delete<Post>(deleted.PostId);

        Assert.Equal(
            ["kept", "staged"],
            await branch.Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .Order()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_CountsWhatTheBranchSaved_WithinAScope(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var branch = new WarpedMemory(
            new MemoryWideCountWarp(memory)
                .AsWarps(),
            memory
        ).Scoped(new OwnerScopes<Post>(post => post.AuthorId, author))
            .NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), author, "staged", 0, DateTime.UnixEpoch));

        Assert.Equal(
            1,
            await branch.Recall()
                .Projection(new PostCountQuery(author))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_CountsTheDetailsOfABlobTheBranchSaved(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .NewBranch();
        await branch.Recall()
            .Projection(new CountQuery<Poster>());
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(new MemoryStream([1, 2]))
            )
        );

        Assert.Equal(
            1,
            await branch.Recall()
                .Projection(new CountQuery<Poster>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_ComesFromTheWarp_WhenTheBranchChangedAnotherEntity(IFreshMemories memories)
    {
        var branch = memories.Memory(
            new GivenPostCountWarp(41)
                .AsWarps()
        ).NewBranch();
        await branch.Save(new User(Guid.NewGuid(), "Ada"));

        Assert.Equal(
            41,
            await branch.Recall()
                .Projection(new PostCountQuery(Guid.NewGuid()))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_Commits_WhenTheBranchSavedAfterAWarpAnswered(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var branch = new WarpedMemory(
            new MemoryWideCountWarp(memory)
                .AsWarps(),
            memory
        ).NewBranch();
        await branch.Recall()
            .Projection(new PostCountQuery(author));
        await branch.Save(new Post(Guid.NewGuid(), author, "staged", 0, DateTime.UnixEpoch));
        await memory.CommitOrThrow(meddlingBranch =>
            meddlingBranch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "another author's", 0, DateTime.UnixEpoch))
        );

        Assert.True(
            await branch.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_LeavesOutTheDetails_WhoseOnlyUploadTheBranchDeleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        await new AwaitedBlobSeed<Poster>(new Poster(id, "Night"), 3, 5_500_000)
            .Plant(memory);
        var branch = memory.NewBranch();
        await branch.Recall()
            .Projection(new CountQuery<Poster>());
        await branch.Delete<BlobUpload<Poster>>(id);

        Assert.Equal(
            0,
            await branch.Recall()
                .Projection(new CountQuery<Poster>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_CountsTheUploadTheBranchBegan(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .NewBranch();
        await branch.Recall()
            .Projection(new CountQuery<BlobUpload<Poster>>());
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new AwaitedContent(3, 5_500_000)
            )
        );

        Assert.Equal(
            1,
            await branch.Recall()
                .Projection(new CountQuery<BlobUpload<Poster>>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_CountsTheDetailsOfABlob_SavedUnderItsClass(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .NewBranch();
        await branch.Recall()
            .Projection(new CountQuery<Poster>());
        await branch.Save(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(new MemoryStream([1, 2]))
            )
        );

        Assert.Equal(
            1,
            await branch.Recall()
                .Projection(new CountQuery<Poster>())
        );
    }
}
