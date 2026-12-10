using Apia.Composition;
using Apia.Memory.Branch.Commit;
using Apia.Query;
using Apia.Scope;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>The promises a use case relies on, run through the memory on every backend; an unreachable backend shows as skipped.</summary>
public sealed class MemoryTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_IsStale_WhenAnEntityItReadAgainMovedInBetween(ITheoryMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps()
        );
        var user = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var late = memory.Branches()
            .Branch();
        await late.Entity<User>(user.UserId);
        var overtaking = memory.Branches()
            .Branch();
        await overtaking.Save(user with { Username = "Ralph" });
        await overtaking.Commit();
        await late.Entity<User>(user.UserId);
        await late.Save(user with { Username = "Grace" });

        Assert.True(
            await late.Commit()
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsTheEntity_WhenSavedAndCommitted(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(user);
        await branch.Commit();

        Assert.Equal(
            user,
            await memory.Entity<User>(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsNotFound_WhenSavedAndNotCommitted(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        await memory.Branches()
            .Branch()
            .Save(user);

        Assert.True(
            await memory.Entity<User>(user.UserId)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_NamesTheIdItHoldsNothingUnder(ITheoryMemories memories)
    {
        var id = Guid.NewGuid();

        Assert.Equal(
            id,
            await memories.Memory(new EmptyWarps())
                .Entity<User>(id)
                .Match(_ => Guid.Empty, missing => missing.Id)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_NamesEveryEntityItSavedOrRemoved(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var saving = memory.Branches()
            .Branch();
        await saving.Save(user);
        await saving.Commit();
        var post = new Post(Guid.NewGuid(), user.UserId, "Hello", 0, DateTime.UtcNow);
        var changing = memory.Branches()
            .Branch();
        await changing.Delete<User>(user.UserId);
        await changing.Save(post);

        Assert.Equal(
            new HashSet<Changed> { new(typeof(User), user.UserId), new(typeof(Post), post.PostId) },
            await changing.Commit()
                .Match(
                    committed => committed.Changes.ToHashSet(),
                    _ => throw new InvalidOperationException("Stale")
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsNotFound_WhenDeleted(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var saving = memory.Branches()
            .Branch();
        await saving.Save(user);
        await saving.Commit();
        var deleting = memory.Branches()
            .Branch();
        await deleting.Delete<User>(user.UserId);
        await deleting.Commit();

        Assert.True(
            await memory.Entity<User>(user.UserId)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsTheLaterEntity_WhenSavedTwice(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var first = memory.Branches()
            .Branch();
        await first.Save(user);
        await first.Commit();
        var second = memory.Branches()
            .Branch();
        await second.Save(user with { Username = "Ralph" });
        await second.Commit();

        Assert.Equal(
            "Ralph",
            await memory.Entity<User>(user.UserId)
                .Match(found => found.Username, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_All_StreamsEveryEntity(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await branch.Save(
            new User(Guid.NewGuid(), "Ralph")
        );
        await branch.Commit();

        Assert.Equal(
            2,
            (
                await memory.All<User>()
                    .ToListAsync()
            ).Count
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Matching_StreamsOnlyEntitiesSatisfyingTheCondition(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "liked", 7, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "unliked", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            "liked",
            (
                await memory.Matching<Post>(post => post.LikeCount > 3)
                    .ToListAsync()
            )
                .Single().Content
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreTheSameOnEveryBackend(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = new User(Guid.NewGuid(), "Ada");
        var post = new Post(Guid.NewGuid(), author.UserId, "Great unit test discovered", 1, DateTime.UtcNow);
        var branch = memory.Branches()
            .Branch();
        await branch.Save(author);
        await branch.Save(post);
        await branch.Save(
            new Comment(Guid.NewGuid(), post.PostId, Guid.NewGuid(), "Mine smells like cat food", DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            new UserPostSummary(post.PostId, "Ada", post.Content, 1, 1, post.CreatedAt),
            (
                await memory.Aggregate(
                    new UserFeedQuery(author.UserId, 20)
                )
                    .ToListAsync()
            )
                .Single()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreEmpty_WhenTheAuthorWroteNothing(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = new User(Guid.NewGuid(), "Ada");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(author);
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Empty(
            await memory.Aggregate(
                new UserFeedQuery(author.UserId, 20)
            )
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreEmpty_WhenTheAuthorIsNotStored(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var unstoredAuthor = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), unstoredAuthor, "written by nobody the memory holds", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Empty(
            await memory.Aggregate(
                new UserFeedQuery(unstoredAuthor, 20)
            )
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_IsTheSameOnEveryBackend(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "one", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), author, "two", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            2,
            await memory.Projection(
                new PostCountQuery(author)
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_ComeFromTheWarp_WhenOneWasGiven(ITheoryMemories memories)
    {
        var author = new User(Guid.NewGuid(), "Ada");
        var memory = memories.Memory(
            new EmptyWarps()
                .With(new HandWrittenUserFeed())
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(author);
        await branch.Save(
            new Post(Guid.NewGuid(), author.UserId, "from the store", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            3,
            (
                await memory.Aggregate(
                    new UserFeedQuery(author.UserId, 3)
                )
                    .ToListAsync()
            ).Count
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Aggregate_Results_ComeFromTheWarp_WhenOneWasGiven(ITheoryMemories memories) =>
        Assert.Equal(
            "from the warp",
            (
                await memories.Memory(
                    new EmptyWarps()
                        .With(
                            new HandWrittenAllPosts(
                                new Post(Guid.NewGuid(), Guid.NewGuid(), "from the warp", 0, DateTime.UnixEpoch)
                            )
                        )
                )
                    .Branches()
                    .Branch()
                    .Aggregate(new AllPostsQuery())
                    .ToListAsync()
            )
                .Single()
                .Content
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Projection_Result_ComesFromTheWarp_WhenOneWasGiven(ITheoryMemories memories) =>
        Assert.Equal(
            41,
            await memories.Memory(
                new EmptyWarps()
                    .With(
                        new HandWrittenPostCount(41)
                    )
            )
                .Branches()
                .Branch()
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_ComesFromTheWarp_WhenOneWasGiven(ITheoryMemories memories)
    {
        var author = Guid.NewGuid();
        var memory = memories.Memory(
            new EmptyWarps()
                .With(
                    new HandWrittenPostCount(41)
                )
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "from the store", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            41,
            await memory.Projection(
                new PostCountQuery(author)
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutAWarp(ITheoryMemories memories)
    {
        var author = new User(Guid.NewGuid(), "Ada");
        var latest = new Post(Guid.NewGuid(), author.UserId, "Great unit test discovered", 1, DateTime.UtcNow);
        var earlier = new Post(
            Guid.NewGuid(),
            author.UserId,
            "written first",
            0,
            DateTime.UtcNow.AddMinutes(-1)
        );
        var plain = memories.Memory(new EmptyWarps());
        var warped = memories.Memory(
            new EmptyWarps()
                .With(new ConditionedUserFeed())
        );
        foreach (var memory in new[] { plain, warped })
        {
            var branch = memory.Branches()
                .Branch();
            await branch.Save(author);
            await branch.Save(latest);
            await branch.Save(earlier);
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
            );
            await branch.Save(
                new Comment(Guid.NewGuid(), latest.PostId, Guid.NewGuid(), "Mine smells like cat food", DateTime.UtcNow)
            );
            await branch.Commit();
        }

        Assert.Equal(
            (
                await plain.Aggregate(
                    new UserFeedQuery(author.UserId, 1)
                )
                    .ToListAsync()
            )
                .Single(),
            (
                await warped.Aggregate(
                    new UserFeedQuery(author.UserId, 1)
                )
                    .ToListAsync()
            )
                .Single()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_IsTheSame_WithAndWithoutAWarp(ITheoryMemories memories)
    {
        var author = Guid.NewGuid();
        var plain = memories.Memory(new EmptyWarps());
        var warped = memories.Memory(
            new EmptyWarps()
                .With(new ConditionedPostCount())
        );
        foreach (var memory in new[] { plain, warped })
        {
            var branch = memory.Branches()
                .Branch();
            await branch.Save(
                new Post(Guid.NewGuid(), author, "one", 0, DateTime.UtcNow)
            );
            await branch.Save(
                new Post(Guid.NewGuid(), author, "two", 0, DateTime.UtcNow)
            );
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
            );
            await branch.Commit();
        }

        Assert.Equal(
            await plain.Projection(
                new PostCountQuery(author)
            ),
            await warped.Projection(
                new PostCountQuery(author)
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_ComesFromTheQuery_WhenTheWarpGivenIsForAnotherQuery(ITheoryMemories memories)
    {
        var author = Guid.NewGuid();
        var memory = memories.Memory(
            new EmptyWarps()
                .With(new ConditionedUserFeed())
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "one", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), author, "two", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            2,
            await memory.Projection(
                new PostCountQuery(author)
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_ReadsItsOwnStagedSave(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(user);

        Assert.Equal(
            user,
            await branch.Entity<User>(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_ReadsItsOwnStagedDelete(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var saving = memory.Branches()
            .Branch();
        await saving.Save(user);
        await saving.Commit();
        var deleting = memory.Branches()
            .Branch();
        await deleting.Delete<User>(user.UserId);

        Assert.True(
            await deleting.Entity<User>(user.UserId)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_ReadsItsOwnStagedSave_ThroughAQuery(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "staged", 0, DateTime.UtcNow)
        );

        Assert.Single(
            await branch.Aggregate(new AllPostsQuery())
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_CountsItsOwnStagedSaves_ThroughAQuery(ITheoryMemories memories)
    {
        var author = Guid.NewGuid();
        var branch = memories.Memory(new EmptyWarps())
            .Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "staged", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), author, "also staged", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );

        Assert.Equal(
            2,
            await branch.Projection(
                new PostCountQuery(author)
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_ReadsEveryTypeItStaged_ThroughAQuery(ITheoryMemories memories)
    {
        var staged = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var author = new User(Guid.NewGuid(), "Ada");
        var post = new Post(Guid.NewGuid(), author.UserId, "staged", 3, staged);
        var branch = memories.Memory(new EmptyWarps())
            .Branches()
            .Branch();
        await branch.Save(author);
        await branch.Save(post);
        await branch.Save(
            new Comment(Guid.NewGuid(), post.PostId, author.UserId, "staged too", staged)
        );

        Assert.Equal(
            new UserPostSummary(post.PostId, author.Username, post.Content, post.LikeCount, 1, staged),
            (
                await branch.Aggregate(
                    new UserFeedQuery(author.UserId, 1)
                )
                    .ToListAsync()
            )
                .Single()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_CountsItsOwnTypeAndTheTypeOfTheQueryItAsks(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "counted", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Measurement(Guid.NewGuid(), 21.5)
        );
        await branch.Save(
            new Measurement(Guid.NewGuid(), 23.0)
        );
        await branch.Commit();

        Assert.Equal(
            3,
            await memory.Projection(new AskedMeasurementCountQuery())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheCommitFailed(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var measurement = new Measurement(Guid.NewGuid(), 21.5);
        var branch = memory.Branches()
            .Branch();
        await branch.Save(measurement);
        await branch.Save(
            new Note(Guid.NewGuid(), "an entity no identity was given for")
        );
        try { await branch.Commit(); } catch (InvalidOperationException) { }

        Assert.True(
            await memory.Entity<Measurement>(measurement.MeasurementId)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsCommitted_WhenNothingItReadChanged(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var reading = memory.Branches()
            .Branch();
        await reading.Entity<User>(user.UserId);
        await reading.Save(user with { Username = "Bart" });

        Assert.True(
            await reading.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenAnEntityItReadChangedSince(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var reading = memory.Branches()
            .Branch();
        await reading.Entity<User>(user.UserId);
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(user with { Username = "Ralph" });
        await meddling.Commit();
        await reading.Save(user with { Username = "Bart" });

        Assert.Equal(
            new[] { new Changed(typeof(User), user.UserId) },
            await reading.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingOnlyTheMovedEntity_WhenItRewroteAnotherItRead(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var moved = new User(Guid.NewGuid(), "Ada");
        var rewritten = new User(Guid.NewGuid(), "Grace");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(moved);
        await seeding.Save(rewritten);
        await seeding.Commit();
        var reading = memory.Branches()
            .Branch();
        await reading.Entity<User>(moved.UserId);
        await reading.Entity<User>(rewritten.UserId);
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(moved with { Username = "Ralph" });
        await meddling.Commit();
        await reading.Save(rewritten with { Username = "Bart" });

        Assert.Equal(
            new[] { new Changed(typeof(User), moved.UserId) },
            await reading.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingEveryEntity_WhenEntitiesOfTwoTypesChangedSince(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var post = new Post(Guid.NewGuid(), user.UserId, "a thought", 0, DateTime.UtcNow);
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Save(post);
        await seeding.Commit();
        var reading = memory.Branches()
            .Branch();
        await reading.Entity<User>(user.UserId);
        await reading.Entity<Post>(post.PostId);
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(user with { Username = "Ralph" });
        await meddling.Save(post with { LikeCount = 1 });
        await meddling.Commit();

        Assert.Equal(
            new HashSet<Changed>
            {
                new(typeof(User), user.UserId),
                new(typeof(Post), post.PostId)
            },
            await reading.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes.ToHashSet()
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsCommitted_WhenOnlyAStreamedEntityChangedSince(ITheoryMemories memories)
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

        Assert.True(
            await streaming.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenAnIdItReadAsAbsentExistsSince(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var reading = memory.Branches()
            .Branch();
        await reading.Entity<User>(user.UserId);
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(user);
        await meddling.Commit();
        await reading.Save(user with { Username = "Bart" });

        Assert.Equal(
            new[] { new Changed(typeof(User), user.UserId) },
            await reading.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingTheEntityOnce_WhenAnIdItReadAsAbsentIsFoundOnASecondRead(
        ITheoryMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var reading = memory.Branches()
            .Branch();
        await reading.Entity<User>(user.UserId);
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(user);
        await meddling.Commit();
        await reading.Entity<User>(user.UserId);
        await reading.Save(user with { Username = "Bart" });

        Assert.Equal(
            new[] { new Changed(typeof(User), user.UserId) },
            await reading.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsCommitted_WhenAnIdItReadAsAbsentIsStillAbsent(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var reading = memory.Branches()
            .Branch();
        await reading.Entity<User>(user.UserId);
        await reading.Save(user);

        Assert.True(
            await reading.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsCommitted_WhenOnlyAStreamedTypeGainedAnEntitySince(ITheoryMemories memories)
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
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsCommitted_WhenTheBranchReadBackItsOwnRemoval(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var deleting = memory.Branches()
            .Branch();
        await deleting.Delete<User>(user.UserId);
        await deleting.Entity<User>(user.UserId);

        Assert.True(
            await deleting.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsWhatTheOtherBranchWrote_WhenTheCommitWentStale(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var reading = memory.Branches()
            .Branch();
        await reading.Entity<User>(user.UserId);
        var meddling = memory.Branches()
            .Branch();
        await meddling.Save(user with { Username = "Ralph" });
        await meddling.Commit();
        await reading.Save(user with { Username = "Bart" });
        await reading.Commit();

        Assert.Equal(
            "Ralph",
            await memory.Entity<User>(user.UserId)
                .Match(found => found.Username, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsNotFound_WhenOutsideTheScope(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow);
        var branch = memory.Branches()
            .Branch();
        await branch.Save(post);
        await branch.Commit();

        Assert.True(
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            )
                .Entity<Post>(post.PostId)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_All_StreamsOnlyEntitiesInsideTheScope(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), author, "also mine", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            2,
            (
                await new ScopedMemory(
                    memory,
                    new EmptyWarps(),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(author)
                        )
                )
                    .All<Post>()
                    .ToListAsync()
            )
                .Count
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_StreamOnlyEntitiesInsideTheScope(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            "mine",
            (
                await new ScopedMemory(
                    memory,
                    new EmptyWarps(),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(author)
                        )
                )
                    .Aggregate(new AllPostsQuery())
                    .ToListAsync()
            )
                .Single().Content
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreEmpty_WhenTheAuthorsPostsAreOutsideTheScope(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var stranger = new User(Guid.NewGuid(), "Ralph");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(stranger);
        await branch.Save(
            new Post(Guid.NewGuid(), stranger.UserId, "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), reader, "mine", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Empty(
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            )
                .Aggregate(
                    new UserFeedQuery(stranger.UserId, 20)
                )
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_StreamsOnlyEntitiesInsideTheScope_ThroughAQuery(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new Post(Guid.NewGuid(), author, "mine, committed", 0, DateTime.UtcNow)
        );
        await seeding.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await seeding.Commit();
        var branch =
            new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new AuthorScope(author)
                    )
            )
                .Branches()
                .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine, staged", 0, DateTime.UtcNow)
        );

        Assert.Equal(
            new[] { "mine, committed", "mine, staged" },
            (
                await branch.Aggregate(new AllPostsQuery())
                    .ToListAsync()
            )
                .Select(post => post.Content)
                .Order()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_CountsOnlyEntitiesInsideTheScope_ThroughAQuery(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var stranger = Guid.NewGuid();
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new Post(Guid.NewGuid(), stranger, "someone else's", 0, DateTime.UtcNow)
        );
        await seeding.Save(
            new Post(Guid.NewGuid(), stranger, "also someone else's", 0, DateTime.UtcNow)
        );
        await seeding.Commit();

        Assert.Equal(
            0,
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            )
                .Branches()
                .Branch()
                .Projection(
                    new PostCountQuery(stranger)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_CountsNothing_WhenTheEntitiesAreOutsideTheScope(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), stranger, "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), stranger, "also someone else's", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            0,
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new AuthorScope(author)
                    )
            )
                .Projection(
                    new PostCountQuery(stranger)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_All_PushesTheScopeCondition_WhenTheScopeStatesOne(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            "mine",
            (
                await new ScopedMemory(
                    memory,
                    new EmptyWarps(),
                    new EmptyScopes()
                        .With(
                            new ConditionedAuthorScope(author)
                        )
                )
                    .All<Post>()
                    .ToListAsync()
            )
                .Single().Content
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheBranchDeletedWhatItHadSaved(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(user);
        await branch.Delete<User>(user.UserId);
        await branch.Commit();

        Assert.True(
            await memory.Entity<User>(user.UserId)
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsTheEntity_WhenTheBranchSavedWhatItHadDeleted(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(user);
        await seeding.Commit();
        var branch = memory.Branches()
            .Branch();
        await branch.Delete<User>(user.UserId);
        await branch.Save(user with { Username = "Ralph" });
        await branch.Commit();

        Assert.Equal(
            "Ralph",
            await memory.Entity<User>(user.UserId)
                .Match(found => found.Username, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Commit_Fails_WhenAnEntitysIdIdentifiesNothing(ITheoryMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .Branches()
            .Branch();
        await branch.Save(
            new User(Guid.Empty, "Ada")
        );

        await Assert.ThrowsAnyAsync<InvalidOperationException>(() => branch.Commit());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Matching_StreamsOnlyEntitiesSatisfyingTheCondition_WhenItNamesAnInstantInUtc(
        ITheoryMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var cutoff = DateTime.UtcNow;
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "after",
                0,
                cutoff.AddMinutes(1)
            )
        );
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "before",
                0,
                cutoff.AddMinutes(-1)
            )
        );
        await branch.Commit();

        Assert.Equal(
            "after",
            (
                await memory.Matching<Post>(post => post.CreatedAt > cutoff)
                    .ToListAsync()
            )
                .Single().Content
        );
    }
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_All_StreamsEveryEntity_WhenOneCommitSavedMoreThanAThousand(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 1500)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var branch = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await branch.Save(post);
        await branch.Commit();

        Assert.Equal(
            posts.OrderBy(post => post.PostId),
            (
                await memory.All<Post>()
                    .ToListAsync()
            )
                .OrderBy(post => post.PostId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_Entity_ReturnsTheLaterEntity_WhenACommitOfManyRewroteIt(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 100)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seeding = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seeding.Save(post);
        await seeding.Commit();
        var rewriting = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await rewriting.Save(post with { Content = "rewritten" });
        await rewriting.Commit();

        Assert.Equal(
            "rewritten",
            await memory.Entity<Post>(posts[42].PostId)
                .Match(found => found.Content, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenACommitOfManyRewroteIt(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 100)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seeding = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seeding.Save(post);
        await seeding.Commit();
        var reading = memory.Branches()
            .Branch();
        await reading.Entity<Post>(posts[42].PostId);
        var rewriting = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await rewriting.Save(post with { Content = "rewritten" });
        await rewriting.Commit();
        await reading.Save(posts[42] with { Content = "read before" });

        Assert.Equal(
            new[] { new Changed(typeof(Post), posts[42].PostId) },
            await reading.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_WritesBothTypes_WhenSavesOfManyPrecedeAWritingOnAReadOfAnotherType(
        ITheoryMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var comment = new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "read", DateTime.UnixEpoch);
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(comment);
        await seeding.Commit();
        var branch = memory.Branches()
            .Branch();
        foreach (var index in Enumerable.Range(0, 100))
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch)
            );
        await branch.Entity<Comment>(comment.CommentId);
        await branch.Save(comment with { Text = "rewritten" });
        await branch.Commit();

        Assert.Equal(
            (100, "rewritten"),
            (
                await memory.All<Post>()
                    .CountAsync(),
                (
                    await memory.Entity<Comment>(comment.CommentId)
                )
                    .Match(found => found.Text, _ => throw new InvalidOperationException("NotFound"))
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenSavesOfManyPrecedeAMovedReadOfAnotherType(
        ITheoryMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var comment = new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "read", DateTime.UnixEpoch);
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(comment);
        await seeding.Commit();
        var branch = memory.Branches()
            .Branch();
        foreach (var index in Enumerable.Range(0, 100))
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch)
            );
        await branch.Entity<Comment>(comment.CommentId);
        var rewriting = memory.Branches()
            .Branch();
        await rewriting.Save(comment with { Text = "rewritten" });
        await rewriting.Commit();
        await branch.Save(comment with { Text = "read before" });

        Assert.Equal(
            new[] { new Changed(typeof(Comment), comment.CommentId) },
            (await branch.Commit())
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenACommitOfManyReadItBeforeItChanged(
        ITheoryMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 100)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seeding = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seeding.Save(post);
        await seeding.Commit();
        var reading = memory.Branches()
            .Branch();
        await reading.Entity<Post>(posts[42].PostId);
        var rewriting = memory.Branches()
            .Branch();
        await rewriting.Save(posts[42] with { Content = "rewritten" });
        await rewriting.Commit();
        foreach (var post in posts)
            await reading.Save(post with { Content = "read before" });

        Assert.Equal(
            new[] { new Changed(typeof(Post), posts[42].PostId) },
            await reading.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_All_StreamsWhatStayed_WhenOneCommitRemovedMostOfAThousand(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 1000)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seeding = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seeding.Save(post);
        await seeding.Commit();
        var removing = memory.Branches()
            .Branch();
        foreach (var post in posts.Where(post => post.LikeCount % 7 != 0))
            await removing.Delete<Post>(post.PostId);
        await removing.Commit();

        Assert.Equal(
            posts.Where(post => post.LikeCount % 7 == 0)
                .OrderBy(post => post.PostId),
            (
                await memory.All<Post>()
                    .ToListAsync()
            )
                .OrderBy(post => post.PostId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsCommitted_WhenACommitOfManyRemovesWhatItRead(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 100)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seeding = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seeding.Save(post);
        await seeding.Commit();
        var removing = memory.Branches()
            .Branch();
        foreach (var post in posts)
        {
            await removing.Entity<Post>(post.PostId);
            await removing.Delete<Post>(post.PostId);
        }

        Assert.True(
            await removing.Commit()
                .Match(_ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenACommitOfManyRemovesWhatMovedSince(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 100)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seeding = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seeding.Save(post);
        await seeding.Commit();
        var removing = memory.Branches()
            .Branch();
        await removing.Entity<Post>(posts[42].PostId);
        var rewriting = memory.Branches()
            .Branch();
        await rewriting.Save(posts[42] with { Content = "rewritten" });
        await rewriting.Commit();
        foreach (var post in posts)
            await removing.Delete<Post>(post.PostId);

        Assert.Equal(
            new[] { new Changed(typeof(Post), posts[42].PostId) },
            await removing.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Entities_All_StreamsEveryEntity_WhenACommitOfManyRemovalsWentStale(ITheoryMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 100)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seeding = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seeding.Save(post);
        await seeding.Commit();
        var removing = memory.Branches()
            .Branch();
        await removing.Entity<Post>(posts[42].PostId);
        var rewriting = memory.Branches()
            .Branch();
        await rewriting.Save(posts[42] with { Content = "rewritten" });
        await rewriting.Commit();
        foreach (var post in posts)
            await removing.Delete<Post>(post.PostId);
        await removing.Commit();

        Assert.Equal(
            100,
            (
                await memory.All<Post>()
                    .ToListAsync()
            ).Count
        );
    }
}
