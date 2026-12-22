using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten;
using Marten.Linq.SoftDeletes;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>What every read and every commit of a Postgres memory sees of soft deletes and hierarchies.</summary>
public sealed class PostgresVisibilityTests
{
    [SkippableFact]
    public async Task Entity_IsNotFound_AfterASoftDelete()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
        );
        var memory = new MediaPostgresMemory(documents);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);
        await using (var deleting = documents.LightweightSession())
        {
            deleting.Delete<Post>(post.PostId);
            await deleting.SaveChangesAsync();
        }

        Assert.IsType<NotFound>(
            (
                await memory.Recall()
                    .Entities<Post>()
                    .Entity(post.PostId)
            ).Value
        );
    }

    [SkippableFact]
    public async Task Versions_LeaveOutASoftDeletedEntity()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
        );
        var memory = new MediaPostgresMemory(documents);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);
        await using (var deleting = documents.LightweightSession())
        {
            deleting.Delete<Post>(post.PostId);
            await deleting.SaveChangesAsync();
        }
        await using var session = documents.LightweightSession();

        Assert.Empty(
            await new PostgresStore<Post>(session, new PostIdentity())
                .Versions([post.PostId])
        );
    }

    [SkippableFact]
    public async Task Commit_IsStale_WhenAnEntityItReadWasSoftDeletedSince()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
        );
        var memory = new MediaPostgresMemory(documents);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        await branch.Entities<Post>()
            .Entity(post.PostId);
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "answer", 0, DateTime.UnixEpoch)
        );
        await using (var deleting = documents.LightweightSession())
        {
            deleting.Delete<Post>(post.PostId);
            await deleting.SaveChangesAsync();
        }

        Assert.Equal(
            [new Changed(typeof(Post), post.PostId)],
            (await branch.Commit())
                .Match(_ => [], stale => stale.Changes)
        );
    }

    [SkippableTheory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Commit_RestoresASoftDeletedEntity_WhenItSavesItsId(int savedCount)
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
        );
        var memory = new MediaPostgresMemory(documents);
        var posts = Enumerable.Range(0, savedCount)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToArray();
        await using (var deleting = documents.LightweightSession())
        {
            deleting.Store(posts);
            await deleting.SaveChangesAsync();
            foreach (var post in posts)
                deleting.Delete<Post>(post.PostId);
            await deleting.SaveChangesAsync();
        }
        var branch = memory.NewBranch();
        foreach (var post in posts)
            await branch.Save(post);
        await branch.CommitOrThrow();

        Assert.Equal(
            savedCount,
            await memory.Recall()
                .Entities<Post>()
                .All()
                .CountAsync()
        );
    }

    [SkippableFact]
    public async Task Commit_RestoresAnEntity_AndLeavesNoRowInThePartitionOfDeletedOnes()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            options =>
                options.Schema.For<Post>()
                    .SoftDeletedWithPartitioning()
        );
        var memory = new MediaPostgresMemory(documents);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);
        await using (var deleting = documents.LightweightSession())
        {
            deleting.Delete<Post>(post.PostId);
            await deleting.SaveChangesAsync();
        }
        await new Seed<Post>(post)
            .Plant(memory);
        await using var session = documents.LightweightSession();

        Assert.Equal(
            1,
            await session.Query<Post>()
                .Where(stored => stored.MaybeDeleted())
                .CountAsync()
        );
    }

    [SkippableFact]
    public async Task Commit_RestoresAnEntity_ThatItReadAsAbsent()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
        );
        var memory = new MediaPostgresMemory(documents);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);
        await using (var deleting = documents.LightweightSession())
        {
            deleting.Delete<Post>(post.PostId);
            await deleting.SaveChangesAsync();
        }
        var branch = memory.NewBranch();
        await branch.Entities<Post>()
            .Entity(post.PostId);
        await branch.Save(post);
        await branch.CommitOrThrow();

        Assert.Equal(
            post,
            await memory.Recall()
                .Entities<Post>()
                .EntityOrThrow(post.PostId)
        );
    }

    [SkippableFact]
    public async Task Write_RestoresTheDocumentOfItsTenantAlone()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            options =>
                options.Schema.For<Post>()
                    .MultiTenanted()
                    .SoftDeleted()
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await using var restoring = documents.LightweightSession("restoring");
        await using var other = documents.LightweightSession("other");
        foreach (var session in new[] { restoring, other })
        {
            session.Store(post);
            await session.SaveChangesAsync();
            session.Delete<Post>(post.PostId);
            await session.SaveChangesAsync();
        }
        await new PostgresStore<Post>(restoring, new PostIdentity())
            .Write(
                [post],
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await restoring.SaveChangesAsync();

        Assert.Equal(
            (1, 0),
            (await restoring.Query<Post>()
                .CountAsync(), await other.Query<Post>()
                    .CountAsync()
            )
        );
    }

    [SkippableFact]
    public async Task Entity_IsNotFound_UnderTheIdOfASiblingSubclass()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            options =>
                options.Schema.For<Medium>()
                    .Identity(medium => medium.MediumId)
                    .AddSubClass<Photo>()
                    .AddSubClass<Clip>()
        );
        var memory = new MediaPostgresMemory(documents);
        var clip = new Clip(Guid.NewGuid());
        await new Seed<Clip>(clip)
            .Plant(memory);

        Assert.IsType<NotFound>(
            (
                await memory.Recall()
                    .Entities<Photo>()
                    .Entity(clip.MediumId)
            ).Value
        );
    }

    [SkippableFact]
    public async Task Entity_GivesTheStoredSubclass_WhenReadAsItsBase()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            options =>
                options.Schema.For<Medium>()
                    .Identity(medium => medium.MediumId)
                    .AddSubClass<Photo>()
                    .AddSubClass<Clip>()
        );
        var memory = new MediaPostgresMemory(documents);
        var clip = new Clip(Guid.NewGuid());
        await new Seed<Clip>(clip)
            .Plant(memory);

        Assert.Equal<Medium>(
            clip,
            await memory.Recall()
                .Entities<Medium>()
                .EntityOrThrow(clip.MediumId)
        );
    }

    [SkippableFact]
    public async Task Commit_NamesTheSubclassItRead_WhenAnotherBranchHasWrittenIt()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            options =>
                options.Schema.For<Medium>()
                    .Identity(medium => medium.MediumId)
                    .AddSubClass<Photo>()
                    .AddSubClass<Clip>()
        );
        var memory = new MediaPostgresMemory(documents);
        var photo = new Photo(Guid.NewGuid());
        await new Seed<Photo>(photo)
            .Plant(memory);
        var branch = memory.NewBranch();
        await branch.Entities<Photo>()
            .Entity(photo.MediumId);
        await branch.Save(photo);
        await new Seed<Photo>(photo)
            .Plant(memory);

        Assert.Equal(
            [new Changed(typeof(Photo), photo.MediumId)],
            (await branch.Commit())
                .Match(_ => [], stale => stale.Changes)
        );
    }

    [SkippableFact]
    public async Task Commit_IsStale_WhenASiblingSubclassTookTheIdItRead()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            options =>
                options.Schema.For<Medium>()
                    .Identity(medium => medium.MediumId)
                    .AddSubClass<Photo>()
                    .AddSubClass<Clip>()
        );
        var memory = new MediaPostgresMemory(documents);
        var photo = new Photo(Guid.NewGuid());
        await new Seed<Photo>(photo)
            .Plant(memory);
        var branch = memory.NewBranch();
        await branch.Entities<Photo>()
            .Entity(photo.MediumId);
        await branch.Save(photo);
        await new Seed<Clip>(
            new Clip(photo.MediumId)
        ).Plant(memory);

        Assert.IsType<Stale>(
            (await branch.Commit()).Value
        );
    }
}
