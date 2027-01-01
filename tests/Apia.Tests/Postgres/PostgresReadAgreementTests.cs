using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Test.Shared;
using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten;
using Marten.Linq.SoftDeletes;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>All reads and commits treat soft deletes and hierarchies the same way.</summary>
public sealed class PostgresReadAgreementTests
{
    [SkippableFact]
    public async Task Entity_IsNotFound_AfterASoftDelete()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
        );
        var memory = new ExamplePostgresMemory(documents);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Post>(post.PostId)));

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
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
        );
        var memory = new ExamplePostgresMemory(documents);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Post>(post.PostId)));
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
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
        );
        var memory = new ExamplePostgresMemory(documents);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        await branch.Entities<Post>()
            .Entity(post.PostId);
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "answer", 0, DateTime.UnixEpoch));
        await AssertMemory.Commits(() => memory.Commit(deleting => deleting.Delete<Post>(post.PostId)));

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
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
        );
        var memory = new ExamplePostgresMemory(documents);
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
        await AssertBranch.Commits(() => branch.Commit());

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
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .SoftDeletedWithPartitioning()
        );
        var memory = new ExamplePostgresMemory(documents);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Post>(post.PostId)));
        await new PlantableEntity<Post>(post)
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
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
        );
        var memory = new ExamplePostgresMemory(documents);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        await AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Post>(post.PostId)));
        var branch = memory.NewBranch();
        await branch.Entities<Post>()
            .Entity(post.PostId);
        await branch.Save(post);
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            post,
            await AssertRecall.Finds(() =>
                memory.Recall()
                    .Entities<Post>()
                    .Entity(post.PostId)
            )
        );
    }

    [SkippableFact]
    public async Task Write_RestoresTheDocumentOfItsTenantAlone()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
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

        var restoredCount = await restoring.Query<Post>()
            .CountAsync();
        Assert.Equal(
            (1, 0),
            (
                restoredCount,
                await other.Query<Post>()
                    .CountAsync()
            )
        );
    }

    [SkippableFact]
    public async Task Entity_IsNotFound_UnderTheIdOfASiblingSubclass()
    {
        var memory = new MediaPostgresMemory(new PostgresServer());
        var clip = new Clip(Guid.NewGuid());
        await new PlantableEntity<Clip>(clip)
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
        var memory = new MediaPostgresMemory(new PostgresServer());
        var clip = new Clip(Guid.NewGuid());
        await new PlantableEntity<Clip>(clip)
            .Plant(memory);

        Assert.Equal<Medium>(
            clip,
            await AssertRecall.Finds(() =>
                memory.Recall()
                    .Entities<Medium>()
                    .Entity(clip.MediumId)
            )
        );
    }

    [SkippableFact]
    public async Task Commit_NamesTheSubclassItRead_WhenAnotherBranchHasWrittenIt()
    {
        var memory = new MediaPostgresMemory(new PostgresServer());
        var photo = new Photo(Guid.NewGuid());
        await new PlantableEntity<Photo>(photo)
            .Plant(memory);
        var branch = memory.NewBranch();
        await branch.Entities<Photo>()
            .Entity(photo.MediumId);
        await branch.Save(photo);
        await new PlantableEntity<Photo>(photo)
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
        var memory = new MediaPostgresMemory(new PostgresServer());
        var photo = new Photo(Guid.NewGuid());
        await new PlantableEntity<Photo>(photo)
            .Plant(memory);
        var branch = memory.NewBranch();
        await branch.Entities<Photo>()
            .Entity(photo.MediumId);
        await branch.Save(photo);
        await new PlantableEntity<Clip>(new Clip(photo.MediumId))
            .Plant(memory);

        Assert.IsType<Stale>((await branch.Commit()).Value);
    }

    [SkippableFact]
    public async Task Commit_IsStale_WhenAForeignKeySortsItsWrites_AndItsReadWasSoftDeleted()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
                    .ForeignKey<User>(post => post.AuthorId)
        );
        var memory = new ExamplePostgresMemory(documents);
        var user = new User(Guid.NewGuid(), "ada");
        var post = new Post(Guid.NewGuid(), user.UserId, "post", 0, DateTime.UnixEpoch);
        await AssertMemory.Commits(() =>
            memory.Commit(async planting =>
            {
                await planting.Save(user);
                await planting.Save(post);
            })
        );
        var branch = memory.NewBranch();
        await branch.Entities<Post>()
            .Entity(post.PostId);
        await branch.Save(user);
        await branch.Save(post);
        await AssertMemory.Commits(() => memory.Commit(deleting => deleting.Delete<Post>(post.PostId)));

        Assert.Equal(
            [new Changed(typeof(Post), post.PostId)],
            (await branch.Commit())
                .Match(_ => [], stale => stale.Changes)
        );
    }

    [SkippableFact]
    public async Task Commit_RemovesAnEntityItRead_WhenAForeignKeySortsItsWrites()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
                    .ForeignKey<User>(post => post.AuthorId)
        );
        var memory = new ExamplePostgresMemory(documents);
        var user = new User(Guid.NewGuid(), "ada");
        var post = new Post(Guid.NewGuid(), user.UserId, "post", 0, DateTime.UnixEpoch);
        await AssertMemory.Commits(() =>
            memory.Commit(async planting =>
            {
                await planting.Save(user);
                await planting.Save(post);
            })
        );
        var branch = memory.NewBranch();
        await branch.Entities<Post>()
            .Entity(post.PostId);
        await branch.Save(user);
        await branch.Delete<Post>(post.PostId);

        Assert.IsType<Committed>(
            (
                await branch.Commit()
            ).Value
        );
    }

    [SkippableFact]
    public async Task Commit_LeavesOneRow_WhereAnIdHadALiveOneAndADeletedOne()
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .SoftDeletedWithPartitioning()
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        await using (var duplicating = documents.LightweightSession())
        {
            duplicating.Store(post);
            await duplicating.SaveChangesAsync();
            duplicating.Delete<Post>(post.PostId);
            await duplicating.SaveChangesAsync();
            duplicating.Store(post);
            await duplicating.SaveChangesAsync();
        }
        await new PlantableEntity<Post>(post with { Content = "rewritten" })
            .Plant(
                new ExamplePostgresMemory(documents)
            );
        await using var session = documents.LightweightSession();

        Assert.Equal(
            1,
            await session.Query<Post>()
                .Where(stored => stored.MaybeDeleted())
                .CountAsync()
        );
    }

    [SkippableTheory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Write_RestoresARow_AsMartenWritesIt(int savedCount)
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .MultiTenanted()
                    .SoftDeleted()
                    .Duplicate(post => post.AuthorId)
                    .Duplicate(post => post.LikeCount)
        );
        var changed = Enumerable.Range(0, savedCount)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToArray();
        await using var restoring = documents.LightweightSession("tenant");
        restoring.Store(
            changed.Select(entity => entity with { AuthorId = Guid.NewGuid(), Content = "old", LikeCount = -1 })
                .ToArray()
        );
        await restoring.SaveChangesAsync();
        restoring.DeleteWhere<Post>(_ => true);
        await restoring.SaveChangesAsync();
        await new PostgresStore<Post>(restoring, new PostIdentity())
            .Write(
                changed,
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await restoring.SaveChangesAsync();
        var restored = await new StoredRows<Post>(restoring)
            .ToArrayAsync();
        await using var storing = documents.LightweightSession("tenant");
        storing.HardDeleteWhere<Post>(_ => true);
        await storing.SaveChangesAsync();
        storing.Store(changed);
        await storing.SaveChangesAsync();

        Assert.Equal(
            await new StoredRows<Post>(storing)
                .ToArrayAsync(),
            restored
        );
    }

    [SkippableTheory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Write_RestoresTheLeastAndTheLastDay_AsMartenWritesThem(int savedCount)
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Rental>()
                    .Identity(rental => rental.RentalId)
                    .SoftDeleted()
                    .Duplicate(rental => rental.DueOn)
        );
        var changed = Enumerable.Range(0, savedCount)
            .Select(index => new Rental(Guid.NewGuid(), index % 2 == 0 ? DateOnly.MaxValue : DateOnly.MinValue))
            .ToArray();
        await using var restoring = documents.LightweightSession("tenant");
        restoring.Store(
            changed.Select(entity => entity with { DueOn = new DateOnly(2026, 1, 1) })
                .ToArray()
        );
        await restoring.SaveChangesAsync();
        restoring.DeleteWhere<Rental>(_ => true);
        await restoring.SaveChangesAsync();
        await new PostgresStore<Rental>(restoring, new RentalIdentity())
            .Write(
                changed,
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await restoring.SaveChangesAsync();
        var restored = await new StoredRows<Rental>(restoring)
            .ToArrayAsync();
        await using var storing = documents.LightweightSession("tenant");
        storing.HardDeleteWhere<Rental>(_ => true);
        await storing.SaveChangesAsync();
        storing.Store(changed);
        await storing.SaveChangesAsync();

        Assert.Equal(
            await new StoredRows<Rental>(storing)
                .ToArrayAsync(),
            restored
        );
    }

    [SkippableTheory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Write_RestoresASubclass_WhoseMemberIsNamedLikeOneOfItsSibling_AsMartenWritesIt(int savedCount)
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Medium>()
                    .Identity(medium => medium.MediumId)
                    .AddSubClass<Reel>()
                    .AddSubClass<Film>()
                    .SoftDeleted()
                    .Duplicate<Film>(film => film.Minutes)
        );
        var changed = Enumerable.Range(0, savedCount)
            .Select(index => new Reel(Guid.NewGuid(), "about ninety"))
            .ToArray();
        await using var restoring = documents.LightweightSession("tenant");
        restoring.Store(
            changed.Select(entity => entity)
                .ToArray()
        );
        await restoring.SaveChangesAsync();
        restoring.DeleteWhere<Medium>(_ => true);
        await restoring.SaveChangesAsync();
        await new PostgresStore<Reel>(restoring, new ReelIdentity())
            .Write(
                changed,
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await restoring.SaveChangesAsync();
        var restored = await new StoredRows<Reel>(restoring)
            .ToArrayAsync();
        await using var storing = documents.LightweightSession("tenant");
        storing.HardDeleteWhere<Medium>(_ => true);
        await storing.SaveChangesAsync();
        storing.Store(changed);
        await storing.SaveChangesAsync();

        Assert.Equal(
            await new StoredRows<Reel>(storing)
                .ToArrayAsync(),
            restored
        );
    }

    [SkippableTheory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Write_RestoresATime_AsMartenWritesIt(int savedCount)
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
                    .Duplicate(post => post.CreatedAt)
        );
        var createdAt = new DateTime(2026, 1, 1)
            .AddTicks(7);
        var changed = Enumerable.Range(0, savedCount)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, createdAt))
            .ToArray();
        await using var restoring = documents.LightweightSession("tenant");
        restoring.Store(
            changed.Select(entity => entity with { Content = "old" })
                .ToArray()
        );
        await restoring.SaveChangesAsync();
        restoring.DeleteWhere<Post>(_ => true);
        await restoring.SaveChangesAsync();
        await new PostgresStore<Post>(restoring, new PostIdentity())
            .Write(
                changed,
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await restoring.SaveChangesAsync();
        var restored = await new StoredRows<Post>(restoring)
            .ToArrayAsync();
        await using var storing = documents.LightweightSession("tenant");
        storing.HardDeleteWhere<Post>(_ => true);
        await storing.SaveChangesAsync();
        storing.Store(changed);
        await storing.SaveChangesAsync();

        Assert.Equal(
            await new StoredRows<Post>(storing)
                .ToArrayAsync(),
            restored
        );
    }

    [SkippableTheory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Commit_RestoresASubclass_AsItsOwnClass(int savedCount)
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Medium>()
                    .Identity(medium => medium.MediumId)
                    .AddSubClass<Photo>()
                    .SoftDeleted()
        );
        var photos = Enumerable.Range(0, savedCount)
            .Select(_ => new Photo(Guid.NewGuid()))
            .ToArray();
        await using var session = documents.LightweightSession();
        session.Store(photos);
        await session.SaveChangesAsync();
        foreach (var photo in photos)
            session.Delete(photo);
        await session.SaveChangesAsync();
        await new PostgresStore<Photo>(session, new PhotoIdentity())
            .Write(
                photos,
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await session.SaveChangesAsync();

        Assert.Equal(
            savedCount,
            await session.Query<Photo>()
                .CountAsync()
        );
    }

    [SkippableTheory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Commit_SavesEachEntityBehindTheOneItRefersTo(int savedCount)
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
            {
                options.Schema.For<Post>()
                    .SoftDeleted()
                    .ForeignKey<User>(post => post.AuthorId);
                options.Schema.For<Comment>()
                    .Identity(comment => comment.CommentId)
                    .ForeignKey<Post>(comment => comment.PostId);
            }
        );
        var user = new User(Guid.NewGuid(), "ada");
        var posts = Enumerable.Range(0, savedCount)
            .Select(index => new Post(Guid.NewGuid(), user.UserId, $"post-{index}", index, DateTime.UnixEpoch))
            .ToArray();
        var branch = new ExamplePostgresMemory(documents)
            .NewBranch();
        foreach (var post in posts)
            await branch.Save(new Comment(Guid.NewGuid(), post.PostId, user.UserId, "comment", DateTime.UnixEpoch));
        foreach (var post in posts)
            await branch.Save(post);
        await branch.Save(user);

        Assert.IsType<Committed>(
            (
                await branch.Commit()
            ).Value
        );
    }
}
