using Apia.Memory.Blobs;
using Apia.Composition;
using Apia.Memory;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Memory.Scope;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using OneOf;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>A commit goes stale exactly when a question its branch asked would now be answered differently, on every backend.</summary>
public sealed class AnswerComparisonTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheQuery_WhenAnotherBranchChangedTheAnswerOfAProjection(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var asking = memory.Branches()
            .Branch();
        await asking.Projection(
            new PostCountQuery(author)
        );
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await meddling.Commit();
        await asking.Save(
            new User(author, "Ada")
        );

        Assert.Equal(
            new[] { new ChangedAnswer($"{new PostCountQuery(author)}") },
            await asking.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheQuery_WhenAnotherBranchChangedTheAnswerOfAnAggregate(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(author);
        await seeding.Commit();
        var asking = memory.Branches()
            .Branch();
        await asking
            .Aggregate(
                new UserFeedQuery(author.UserId, 10)
            )
            .ToListAsync();
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(
            new Post(Guid.NewGuid(), author.UserId, "a thought", 0, DateTime.UtcNow)
        );
        await meddling.Commit();
        await asking.Save(
            new Measurement(Guid.NewGuid(), 1)
        );

        Assert.Equal(
            new[] { new ChangedAnswer($"{new UserFeedQuery(author.UserId, 10)}") },
            await asking.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheRead_WhenAnotherBranchChangedAnEntityTheBranchReadAll(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var streaming = memory.Branches()
            .Branch();
        await streaming.All<User>()
            .ToListAsync();
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(user with { Username = "Ralph" });
        await meddling.Commit();
        await streaming.Save(
            new Post(Guid.NewGuid(), user.UserId, "a thought", 0, DateTime.UtcNow)
        );

        Assert.Equal(
            new[] { new ChangedAnswer("AllEntitiesQuery { EntityType = Apia.Tests.Entities.User }") },
            await streaming.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenAnotherBranchAddedAnEntityToATypeTheBranchReadAll(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var streaming = memory.Branches()
            .Branch();
        await streaming.All<User>()
            .ToListAsync();
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(
            new User(Guid.NewGuid(), "Ralph")
        );
        await meddling.Commit();
        await streaming.Save(
            new User(Guid.NewGuid(), "Bart")
        );

        Assert.True(
            await streaming.Commit()
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheRead_WhenAnotherBranchChangedWhatTheBranchReadMatching(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var asking = memory.Branches()
            .Branch();
        await asking.Matching<Post>(post => post.AuthorId == author)
            .ToListAsync();
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await meddling.Commit();
        await asking.Save(
            new User(author, "Ada")
        );

        Assert.StartsWith(
            "MatchingEntitiesQuery { EntityType = Apia.Tests.Entities.Post, Conditions = [post => (post.AuthorId == ",
            await asking.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Answers.Single().Query
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenTheBranchStagedAnEntityOfTheTypeItCounted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var booking = memory.Branches()
            .Branch();
        await booking.Projection(
            new PostCountQuery(author)
        );
        await booking.Save(
            new Post(Guid.NewGuid(), author, "booked", 0, DateTime.UtcNow)
        );

        Assert.True(
            await booking.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenTheCountedTypeWasWrittenElsewhereBesideTheBranchsOwnEntity(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var booking = memory.Branches()
            .Branch();
        await booking.Projection(
            new PostCountQuery(author)
        );
        await booking.Save(
            new Post(Guid.NewGuid(), author, "booked", 0, DateTime.UtcNow)
        );
        var elsewhere = memory.Branches()
            .Branch();
        await elsewhere.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await elsewhere.Commit();

        Assert.True(
            await booking.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAnotherBranchsWriteLeftTheAnswerAsItWas(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var asking = memory.Branches()
            .Branch();
        await asking.Projection(
            new PostCountQuery(author)
        );
        var elsewhere = memory.Branches()
            .Branch();
        await elsewhere.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await elsewhere.Commit();
        await asking.Save(
            new User(author, "Ada")
        );

        Assert.True(
            await asking.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenTheAnswerChangedAndChangedBack(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var post = new Post(Guid.NewGuid(), author, "fleeting", 0, DateTime.UtcNow);
        var asking = memory.Branches()
            .Branch();
        await asking.Projection(
            new PostCountQuery(author)
        );
        var adding = memory.Branches()
            .Branch();
        await adding.Save(post);
        await adding.Commit();
        var removing = memory.Branches()
            .Branch();
        await removing.Delete<Post>(post.PostId);
        await removing.Commit();
        await asking.Save(
            new User(author, "Ada")
        );

        Assert.True(
            await asking.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAnAnswerHoldingACollectionStayedAsItWas(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new Post(Guid.NewGuid(), author, "first", 0, DateTime.UtcNow)
        );
        await seeding.Save(
            new Post(Guid.NewGuid(), author, "second", 0, DateTime.UtcNow)
        );
        await seeding.Commit();
        var asking = memory.Branches()
            .Branch();
        await asking.Projection(
            new AuthoredPostIdsQuery(author)
        );
        var elsewhere = memory.Branches()
            .Branch();
        await elsewhere.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await elsewhere.Commit();
        await asking.Save(
            new User(author, "Ada")
        );

        Assert.True(
            await asking.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenTheBranchStreamedATypeAndNothingWroteItSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await seeding.Commit();
        var streaming = memory.Branches()
            .Branch();
        await streaming.All<User>()
            .ToListAsync();
        var elsewhere = memory.Branches()
            .Branch();
        await elsewhere.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "a thought", 0, DateTime.UtcNow)
        );
        await elsewhere.Commit();
        await streaming.Save(
            new User(Guid.NewGuid(), "Bart")
        );

        Assert.True(
            await streaming.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenAnotherBranchReplacedABlobOfAReadStream(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(new MemoryStream())
            )
        );
        await seeding.Commit();
        var asking = memory.Branches()
            .Branch();
        await asking
            .All<AsBlob<Poster>>()
            .ToListAsync();
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(
            new AsBlob<Poster>(
                new Poster(id, "Day"),
                new GivenContent(new MemoryStream())
            )
        );
        await meddling.Commit();
        await asking.Save(
            new User(Guid.NewGuid(), "Ada")
        );

        Assert.IsType<Stale>(
            (await asking.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_Commits_WhenAnAnswerOfSeveralOutcomesStands(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var sought = Guid.NewGuid();
        var asking = memory.Branches()
            .Branch();
        await asking.Projection(
            new AsProjectionQuery<OneOf<Post, NotFound>>(recall => recall.Entity<Post>(sought))
        );
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UnixEpoch)
        );
        await meddling.Commit();
        await asking.Save(
            new User(Guid.NewGuid(), "Ada")
        );

        Assert.IsType<Committed>(
            (await asking.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenAnAnswerOfSeveralOutcomesChanged(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var sought = Guid.NewGuid();
        var asking = memory.Branches()
            .Branch();
        await asking.Projection(
            new AsProjectionQuery<OneOf<Post, NotFound>>(recall => recall.Entity<Post>(sought))
        );
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(
            new Post(sought, Guid.NewGuid(), "arrived", 0, DateTime.UnixEpoch)
        );
        await meddling.Commit();
        await asking.Save(
            new User(Guid.NewGuid(), "Ada")
        );

        Assert.IsType<Stale>(
            (await asking.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAnotherBranchWroteBesideTheScopeOfTheQuery(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var asking = new ScopedMemory(
            memory,
            new EmptyWarps(),
            new EmptyScopes()
                .With(
                    new AuthorScope(author)
                )
        )
            .Branches()
            .Branch();
        await asking
            .Aggregate(new AllPostsQuery())
            .ToListAsync();
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "a thought", 0, DateTime.UtcNow)
        );
        await meddling.Commit();
        await asking.Save(
            new User(author, "Ada")
        );

        Assert.IsType<Committed>(
            (await asking.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheQuery_WhenAnotherBranchWroteWithinTheScopeOfTheQuery(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var asking = new ScopedMemory(
            memory,
            new EmptyWarps(),
            new EmptyScopes()
                .With(
                    new AuthorScope(author)
                )
        )
            .Branches()
            .Branch();
        await asking
            .Aggregate(new AllPostsQuery())
            .ToListAsync();
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await meddling.Commit();
        await asking.Save(
            new User(author, "Ada")
        );

        Assert.Equal(
            new[] { new ChangedAnswer($"{new AllPostsQuery()}") },
            await asking.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingEveryQuery_WhenSeveralTasksAskedAtOnce(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var authors = Enumerable.Range(0, 8)
            .Select(_ => Guid.NewGuid())
            .ToList();
        var asking = memory.Branches()
            .Branch();
        await Task.WhenAll(
            authors.Select(author =>
                Task.Run(() =>
                    asking.Projection(
                        new PostCountQuery(author)
                    )
                )
            )
        );
        var meddling = memory.Branches()
            .Branch();
        foreach (var author in authors)
            await meddling.Save(
                new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
            );
        await meddling.Commit();
        await asking.Save(
            new User(Guid.NewGuid(), "Ada")
        );

        Assert.Equal(
            authors.Count,
            await asking.Commit()
                .Match(_ => 0, stale => stale.Answers.Count)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenAnAnswerChangedBesideIt(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var asking = memory.Branches()
            .Branch();
        await asking.Entity<User>(user.UserId);
        await asking.Projection(
            new PostCountQuery(user.UserId)
        );
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(user);
        await meddling.Save(
            new Post(Guid.NewGuid(), user.UserId, "a thought", 0, DateTime.UtcNow)
        );
        await meddling.Commit();
        await asking.Save(
            new Measurement(Guid.NewGuid(), 1)
        );

        Assert.Equal(
            new[] { new Changed(typeof(User), user.UserId) },
            await asking.Commit()
                .Match(
                    _ => Array.Empty<Changed>(),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenAQueryThatAnsweredThrowsNow(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await seeding.Commit();
        var asking = memory.Branches()
            .Branch();
        await asking.Projection(
            new AsProjectionQuery<User>(async recall =>
                await recall.Matching<User>(user => user.Username == "Ada")
                    .SingleAsync()
            )
        );
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await meddling.Commit();
        await asking.Save(
            new Measurement(Guid.NewGuid(), 1)
        );

        Assert.IsType<Stale>(
            (await asking.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenItsOwnSaveMakesUpForAnEntityGoneFromTheAnswer(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var counted = new Post(Guid.NewGuid(), author, "counted", 0, DateTime.UnixEpoch);
        var saved = new Post(Guid.NewGuid(), author, "saved", 0, DateTime.UnixEpoch);
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(counted);
        await seeding.Commit();
        var asking = memory.Branches()
            .Branch();
        await asking.Projection(
            new AsProjectionQuery<int>(async recall =>
            {
                var count = await recall.Matching<Post>(post => post.AuthorId == author)
                    .CountAsync();
                // Another task's save, which lands before the query has answered.
                await asking.Save(saved);
                return count;
            })
        );
        var meddling = memory.Branches()
            .Branch();
        await meddling.Delete<Post>(counted.PostId);
        await meddling.Commit();

        Assert.IsType<Stale>(
            (await asking.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAnEntityTheQueryReadByIdChangedBack(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var asking = memory.Branches()
            .Branch();
        await asking.Projection(
            new AsProjectionQuery<OneOf<User, NotFound>>(recall => recall.Entity<User>(user.UserId))
        );
        var renaming = memory.Branches()
            .Branch();
        await renaming.Save(user with { Username = "Ralph" });
        await renaming.Commit();
        var restoring = memory.Branches()
            .Branch();
        await restoring.Save(user);
        await restoring.Commit();
        await asking.Save(
            new Measurement(Guid.NewGuid(), 1)
        );

        Assert.IsType<Committed>(
            (await asking.Commit())
                .Value
        );
    }
}
