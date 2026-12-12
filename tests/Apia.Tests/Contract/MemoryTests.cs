using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>What a memory of every backend promises.</summary>
public sealed class MemoryTests
{
    // The most changes a file log takes before a commit merges them into the index.
    private const int MAX_FILE_LOG_CHANGES = 256;

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_IsStale_WhenAnEntityItReadAgainMovedInBetween(IFreshMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps()
        );
        var user = new User(Guid.NewGuid(), "Ada");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var lateBranch = memory.Branches()
            .Branch();
        await lateBranch.Entity<User>(user.UserId);
        var overtakingBranch = memory.Branches()
            .Branch();
        await overtakingBranch.Save(user with { Username = "Ralph" });
        await overtakingBranch.Commit();
        await lateBranch.Entity<User>(user.UserId);
        await lateBranch.Save(user with { Username = "Grace" });

        Assert.True(
            await lateBranch.Commit()
                .Match(_ => false, stale => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsTheEntity_WhenSavedAndCommitted(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenSavedAndNotCommitted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        await memory.Branches()
            .Branch()
            .Save(user);

        Assert.True(
            await memory.Entity<User>(user.UserId)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_NamesTheIdItHoldsNothingUnder(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_NamesEveryEntityItSavedOrRemoved(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var savingBranch = memory.Branches()
            .Branch();
        await savingBranch.Save(user);
        await savingBranch.Commit();
        var post = new Post(Guid.NewGuid(), user.UserId, "Hello", 0, DateTime.UtcNow);
        var changingBranch = memory.Branches()
            .Branch();
        await changingBranch.Delete<User>(user.UserId);
        await changingBranch.Save(post);

        Assert.Equal(
            new HashSet<Changed> { new(typeof(User), user.UserId), new(typeof(Post), post.PostId) },
            await changingBranch.Commit()
                .Match(
                    committed => committed.Changes.ToHashSet(),
                    _ => throw new InvalidOperationException("Stale")
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenDeleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var savingBranch = memory.Branches()
            .Branch();
        await savingBranch.Save(user);
        await savingBranch.Commit();
        var deletingBranch = memory.Branches()
            .Branch();
        await deletingBranch.Delete<User>(user.UserId);
        await deletingBranch.Commit();

        Assert.True(
            await memory.Entity<User>(user.UserId)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsTheLaterEntity_WhenSavedTwice(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var firstBranch = memory.Branches()
            .Branch();
        await firstBranch.Save(user);
        await firstBranch.Commit();
        var secondBranch = memory.Branches()
            .Branch();
        await secondBranch.Save(user with { Username = "Ralph" });
        await secondBranch.Commit();

        Assert.Equal(
            "Ralph",
            await memory.Entity<User>(user.UserId)
                .Match(found => found.Username, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_StreamsEveryEntity(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsOnlyEntitiesSatisfyingTheCondition(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_StreamsEntitiesInTheOrderOfTheirIds(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var ids = AscendingIds(8);
        var branch = memory.Branches()
            .Branch();
        foreach (var id in Enumerable.Reverse(ids))
            await branch.Save(
                new User(id, $"user-{id:N}")
            );
        await branch.Commit();

        Assert.Equal(
            ids,
            await memory.All<User>()
                .Select(user => user.UserId)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_StreamsEntitiesInTheOrderOfTheirIds_WhenCommittedApart(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var earlierIds = AscendingIds(MAX_FILE_LOG_CHANGES + 1);
        var laterIds = AscendingIds(8);
        // More than a file log holds go first, so the later entities lie in the log and the earlier ones in the index.
        foreach (var ids in new[] { earlierIds, laterIds })
        {
            var branch = memory.Branches()
                .Branch();
            foreach (var id in Enumerable.Reverse(ids))
                await branch.Save(
                    new User(id, $"user-{id:N}")
                );
            await branch.Commit();
        }

        Assert.Equal(
            Ascending(
                earlierIds.Concat(laterIds)
            ),
            await memory.All<User>()
                .Select(user => user.UserId)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsEntitiesInTheOrderOfTheirIds(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var ids = AscendingIds(8);
        var likedIds = ids.Where((_, index) => index % 2 == 0)
            .ToList();
        var branch = memory.Branches()
            .Branch();
        foreach (var id in Enumerable.Reverse(ids))
            await branch.Save(
                new Post(
                    id,
                    Guid.NewGuid(),
                    $"post-{id:N}",
                    likedIds.Contains(id) ? 7 : 0,
                    DateTime.UtcNow
                )
            );
        await branch.Commit();

        Assert.Equal(
            likedIds,
            await memory.Matching<Post>(post => post.LikeCount > 3)
                .Select(post => post.PostId)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_All_StreamsStoredAndStagedEntitiesInTheOrderOfTheirIds(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var ids = AscendingIds(12);
        var storedIds = ids.Where((_, index) => index % 3 != 1)
            .ToList();
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var id in Enumerable.Reverse(storedIds))
            await seedingBranch.Save(
                new User(id, $"user-{id:N}")
            );
        await seedingBranch.Commit();
        var stagingBranch = memory.Branches()
            .Branch();
        foreach (var id in
            ids.Except(storedIds)
                .Reverse()
        )
            await stagingBranch.Save(
                new User(id, $"user-{id:N}")
            );

        Assert.Equal(
            ids,
            await stagingBranch.All<User>()
                .Select(user => user.UserId)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_AreTheSameOnEveryBackend(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_AreEmpty_WhenTheAuthorWroteNothing(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_AreEmpty_WhenTheAuthorIsNotStored(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_Result_IsTheSameOnEveryBackend(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_ComeFromTheWarp_WhenOneWasGiven(IFreshMemories memories)
    {
        var author = new User(Guid.NewGuid(), "Ada");
        var memory = memories.Memory(
            new EmptyWarps()
                .With(new BlankUserFeedWarp())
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Aggregate_Results_ComeFromTheWarp_WhenOneWasGiven(IFreshMemories memories) =>
        Assert.Equal(
            "from the warp",
            (
                await memories.Memory(
                    new EmptyWarps()
                        .With(
                            new GivenAllPostsWarp(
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Projection_Result_ComesFromTheWarp_WhenOneWasGiven(IFreshMemories memories) =>
        Assert.Equal(
            41,
            await memories.Memory(
                new EmptyWarps()
                    .With(
                        new GivenPostCountWarp(41)
                    )
            )
                .Branches()
                .Branch()
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_Result_ComesFromTheWarp_WhenOneWasGiven(IFreshMemories memories)
    {
        var author = Guid.NewGuid();
        var memory = memories.Memory(
            new EmptyWarps()
                .With(
                    new GivenPostCountWarp(41)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutAWarp(IFreshMemories memories)
    {
        var author = new User(Guid.NewGuid(), "Ada");
        var latestPost = new Post(Guid.NewGuid(), author.UserId, "Great unit test discovered", 1, DateTime.UtcNow);
        var earlierPost = new Post(
            Guid.NewGuid(),
            author.UserId,
            "written first",
            0,
            DateTime.UtcNow.AddMinutes(-1)
        );
        var warplessMemory = memories.Memory(new EmptyWarps());
        var warpedMemory = memories.Memory(
            new EmptyWarps()
                .With(new ConditionedUserFeedWarp())
        );
        foreach (var memory in new[] { warplessMemory, warpedMemory })
        {
            var branch = memory.Branches()
                .Branch();
            await branch.Save(author);
            await branch.Save(latestPost);
            await branch.Save(earlierPost);
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
            );
            await branch.Save(
                new Comment(Guid.NewGuid(), latestPost.PostId, Guid.NewGuid(), "Mine smells like cat food", DateTime.UtcNow)
            );
            await branch.Commit();
        }

        Assert.Equal(
            (
                await warplessMemory.Aggregate(
                    new UserFeedQuery(author.UserId, 1)
                )
                    .ToListAsync()
            )
                .Single(),
            (
                await warpedMemory.Aggregate(
                    new UserFeedQuery(author.UserId, 1)
                )
                    .ToListAsync()
            )
                .Single()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_Result_IsTheSame_WithAndWithoutAWarp(IFreshMemories memories)
    {
        var author = Guid.NewGuid();
        var warplessMemory = memories.Memory(new EmptyWarps());
        var warpedMemory = memories.Memory(
            new EmptyWarps()
                .With(new ConditionedPostCountWarp())
        );
        foreach (var memory in new[] { warplessMemory, warpedMemory })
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
            await warplessMemory.Projection(
                new PostCountQuery(author)
            ),
            await warpedMemory.Projection(
                new PostCountQuery(author)
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_Result_ComesFromTheQuery_WhenTheWarpGivenIsForAnotherQuery(IFreshMemories memories)
    {
        var author = Guid.NewGuid();
        var memory = memories.Memory(
            new EmptyWarps()
                .With(new ConditionedUserFeedWarp())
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Recall_ReadsItsOwnStagedSave(IFreshMemories memories)
    {
        var user = new User(Guid.NewGuid(), "Ada");
        var branch = memories.Memory(new EmptyWarps())
            .Branches()
            .Branch();
        await branch.Save(user);

        Assert.Equal(
            user,
            await branch.Entity<User>(user.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Recall_ReadsItsOwnStagedDelete(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var savingBranch = memory.Branches()
            .Branch();
        await savingBranch.Save(user);
        await savingBranch.Commit();
        var deletingBranch = memory.Branches()
            .Branch();
        await deletingBranch.Delete<User>(user.UserId);

        Assert.True(
            await deletingBranch.Entity<User>(user.UserId)
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Recall_ReadsItsOwnStagedSave_ThroughAQuery(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .Branches()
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Recall_CountsItsOwnStagedSaves_ThroughAQuery(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Recall_ReadsEveryEntityItStaged_ThroughAQuery(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_Result_CountsItsOwnEntityAndTheEntityOfTheQueryItAsks(IFreshMemories memories)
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
            await memory.Projection(new PostAndMeasurementCountQuery())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenNothingItReadChanged(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var readingBranch = memory.Branches()
            .Branch();
        await readingBranch.Entity<User>(user.UserId);
        await readingBranch.Save(user with { Username = "Bart" });

        Assert.True(
            await readingBranch.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenAnEntityItReadChangedSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var readingBranch = memory.Branches()
            .Branch();
        await readingBranch.Entity<User>(user.UserId);
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(user with { Username = "Ralph" });
        await meddlingBranch.Commit();
        await readingBranch.Save(user with { Username = "Bart" });

        Assert.Equal(
            new[] { new Changed(typeof(User), user.UserId) },
            await readingBranch.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingOnlyTheMovedEntity_WhenItRewroteAnotherItRead(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var movedUser = new User(Guid.NewGuid(), "Ada");
        var rewrittenUser = new User(Guid.NewGuid(), "Grace");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(movedUser);
        await seedingBranch.Save(rewrittenUser);
        await seedingBranch.Commit();
        var readingBranch = memory.Branches()
            .Branch();
        await readingBranch.Entity<User>(movedUser.UserId);
        await readingBranch.Entity<User>(rewrittenUser.UserId);
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(movedUser with { Username = "Ralph" });
        await meddlingBranch.Commit();
        await readingBranch.Save(rewrittenUser with { Username = "Bart" });

        Assert.Equal(
            new[] { new Changed(typeof(User), movedUser.UserId) },
            await readingBranch.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingEveryEntity_WhenTwoDifferentEntitiesChangedSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var post = new Post(Guid.NewGuid(), user.UserId, "a thought", 0, DateTime.UtcNow);
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(user);
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var readingBranch = memory.Branches()
            .Branch();
        await readingBranch.Entity<User>(user.UserId);
        await readingBranch.Entity<Post>(post.PostId);
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(user with { Username = "Ralph" });
        await meddlingBranch.Save(post with { LikeCount = 1 });
        await meddlingBranch.Commit();

        Assert.Equal(
            new HashSet<Changed>
            {
                new(typeof(User), user.UserId),
                new(typeof(Post), post.PostId)
            },
            await readingBranch.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes.ToHashSet()
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenAnIdItReadAsAbsentExistsSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var readingBranch = memory.Branches()
            .Branch();
        await readingBranch.Entity<User>(user.UserId);
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(user);
        await meddlingBranch.Commit();
        await readingBranch.Save(user with { Username = "Bart" });

        Assert.Equal(
            new[] { new Changed(typeof(User), user.UserId) },
            await readingBranch.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheEntityOnce_WhenAnIdItReadAsAbsentIsFoundOnASecondRead(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var readingBranch = memory.Branches()
            .Branch();
        await readingBranch.Entity<User>(user.UserId);
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(user);
        await meddlingBranch.Commit();
        await readingBranch.Entity<User>(user.UserId);
        await readingBranch.Save(user with { Username = "Bart" });

        Assert.Equal(
            new[] { new Changed(typeof(User), user.UserId) },
            await readingBranch.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAnIdItReadAsAbsentIsStillAbsent(IFreshMemories memories)
    {
        var user = new User(Guid.NewGuid(), "Ada");
        var readingBranch = memories.Memory(new EmptyWarps())
            .Branches()
            .Branch();
        await readingBranch.Entity<User>(user.UserId);
        await readingBranch.Save(user);

        Assert.True(
            await readingBranch.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenTheBranchReadBackItsOwnRemoval(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var deletingBranch = memory.Branches()
            .Branch();
        await deletingBranch.Delete<User>(user.UserId);
        await deletingBranch.Entity<User>(user.UserId);

        Assert.True(
            await deletingBranch.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsWhatTheOtherBranchWrote_WhenTheCommitWentStale(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var readingBranch = memory.Branches()
            .Branch();
        await readingBranch.Entity<User>(user.UserId);
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(user with { Username = "Ralph" });
        await meddlingBranch.Commit();
        await readingBranch.Save(user with { Username = "Bart" });
        await readingBranch.Commit();

        Assert.Equal(
            "Ralph",
            await memory.Entity<User>(user.UserId)
                .Match(found => found.Username, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenOutsideTheScope(IFreshMemories memories)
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
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_StreamsOnlyEntitiesInsideTheScope(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_StreamOnlyEntitiesInsideTheScope(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_AreEmpty_WhenTheAuthorsPostsAreOutsideTheScope(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Recall_StreamsOnlyEntitiesInsideTheScope_ThroughAQuery(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(
            new Post(Guid.NewGuid(), author, "mine, committed", 0, DateTime.UtcNow)
        );
        await seedingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await seedingBranch.Commit();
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Recall_CountsOnlyEntitiesInsideTheScope_ThroughAQuery(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var stranger = Guid.NewGuid();
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(
            new Post(Guid.NewGuid(), stranger, "someone else's", 0, DateTime.UtcNow)
        );
        await seedingBranch.Save(
            new Post(Guid.NewGuid(), stranger, "also someone else's", 0, DateTime.UtcNow)
        );
        await seedingBranch.Commit();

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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_Result_CountsNothing_WhenTheEntitiesAreOutsideTheScope(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_PushesTheScopeCondition_WhenTheScopeStatesOne(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsNotFound_WhenTheBranchDeletedWhatItHadSaved(IFreshMemories memories)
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
                .Match(_ => false, notFound => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsTheEntity_WhenTheBranchSavedWhatItHadDeleted(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_Fails_WhenAnEntitysIdIdentifiesNothing(IFreshMemories memories)
    {
        var branch = memories.Memory(new EmptyWarps())
            .Branches()
            .Branch();

        await Assert.ThrowsAnyAsync<InvalidOperationException>(() =>
            branch.Save(
                new User(Guid.Empty, "Ada")
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Matching_StreamsOnlyEntitiesSatisfyingTheCondition_WhenItNamesAnInstantInUtc(
        IFreshMemories memories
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_StreamsEveryEntity_WhenOneCommitSavedMoreThanAThousand(IFreshMemories memories)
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_Entity_ReturnsTheLaterEntity_WhenACommitOfManyRewroteIt(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 100)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var rewritingBranch = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await rewritingBranch.Save(post with { Content = "rewritten" });
        await rewritingBranch.Commit();

        Assert.Equal(
            "rewritten",
            await memory.Entity<Post>(posts[42].PostId)
                .Match(found => found.Content, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenACommitOfManyRewroteIt(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 100)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var readingBranch = memory.Branches()
            .Branch();
        await readingBranch.Entity<Post>(posts[42].PostId);
        var rewritingBranch = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await rewritingBranch.Save(post with { Content = "rewritten" });
        await rewritingBranch.Commit();
        await readingBranch.Save(posts[42] with { Content = "read before" });

        Assert.Equal(
            new[] { new Changed(typeof(Post), posts[42].PostId) },
            await readingBranch.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_WritesBothEntities_WhenSavesOfManyPrecedeAWritingOnAReadOfAnotherEntity(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var comment = new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "read", DateTime.UnixEpoch);
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(comment);
        await seedingBranch.Commit();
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenSavesOfManyPrecedeAMovedReadOfAnotherEntity(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var comment = new Comment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "read", DateTime.UnixEpoch);
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(comment);
        await seedingBranch.Commit();
        var branch = memory.Branches()
            .Branch();
        foreach (var index in Enumerable.Range(0, 100))
            await branch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch)
            );
        await branch.Entity<Comment>(comment.CommentId);
        var rewritingBranch = memory.Branches()
            .Branch();
        await rewritingBranch.Save(comment with { Text = "rewritten" });
        await rewritingBranch.Commit();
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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenACommitOfManyReadItBeforeItChanged(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 100)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var readingBranch = memory.Branches()
            .Branch();
        await readingBranch.Entity<Post>(posts[42].PostId);
        var rewritingBranch = memory.Branches()
            .Branch();
        await rewritingBranch.Save(posts[42] with { Content = "rewritten" });
        await rewritingBranch.Commit();
        foreach (var post in posts)
            await readingBranch.Save(post with { Content = "read before" });

        Assert.Equal(
            new[] { new Changed(typeof(Post), posts[42].PostId) },
            await readingBranch.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_StreamsWhatStayed_WhenOneCommitRemovedMostOfAThousand(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 1000)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var removingBranch = memory.Branches()
            .Branch();
        foreach (var post in posts.Where(post => post.LikeCount % 7 != 0))
            await removingBranch.Delete<Post>(post.PostId);
        await removingBranch.Commit();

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
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenACommitOfManyRemovesWhatItRead(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 100)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var removingBranch = memory.Branches()
            .Branch();
        foreach (var post in posts)
        {
            await removingBranch.Entity<Post>(post.PostId);
            await removingBranch.Delete<Post>(post.PostId);
        }

        Assert.True(
            await removingBranch.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenACommitOfManyRemovesWhatMovedSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 100)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var removingBranch = memory.Branches()
            .Branch();
        await removingBranch.Entity<Post>(posts[42].PostId);
        var rewritingBranch = memory.Branches()
            .Branch();
        await rewritingBranch.Save(posts[42] with { Content = "rewritten" });
        await rewritingBranch.Commit();
        foreach (var post in posts)
            await removingBranch.Delete<Post>(post.PostId);

        Assert.Equal(
            new[] { new Changed(typeof(Post), posts[42].PostId) },
            await removingBranch.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Changes
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entities_All_StreamsEveryEntity_WhenACommitOfManyRemovalsWentStale(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var posts = Enumerable.Range(0, 100)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToList();
        var seedingBranch = memory.Branches()
            .Branch();
        foreach (var post in posts)
            await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var removingBranch = memory.Branches()
            .Branch();
        await removingBranch.Entity<Post>(posts[42].PostId);
        var rewritingBranch = memory.Branches()
            .Branch();
        await rewritingBranch.Save(posts[42] with { Content = "rewritten" });
        await rewritingBranch.Commit();
        foreach (var post in posts)
            await removingBranch.Delete<Post>(post.PostId);
        await removingBranch.Commit();

        Assert.Equal(
            100,
            (
                await memory.All<Post>()
                    .ToListAsync()
            ).Count
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Recall_Projection_Throws_WhenTheQueryAnswersDifferentlyTheSecondTime(IFreshMemories memories)
    {
        Assert.Contains(
            $"{new TimesAskedQuery([])}",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    memories.Memory(new EmptyWarps())
                        .Projection(
                            new TimesAskedQuery([])
                        )
                )
            ).Message
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Recall_Aggregate_Throws_WhenTheQueryAnswersDifferentlyTheSecondTime(IFreshMemories memories)
    {
        Assert.Contains(
            $"{new TimesAskedResultsQuery([])}",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                    await memories.Memory(new EmptyWarps())
                        .Aggregate(
                            new TimesAskedResultsQuery([])
                        )
                        .ToListAsync()
                )
            ).Message
        );
    }

    /// <summary>As many fresh ids, ascending as their 32 hexadecimal digits compare.</summary>
    private static List<Guid> AscendingIds(int count) =>
        Ascending(
            Enumerable.Range(0, count)
                .Select(_ => Guid.NewGuid())
        );

    /// <summary>The ids, ascending as their 32 hexadecimal digits compare.</summary>
    private static List<Guid> Ascending(IEnumerable<Guid> ids) =>
        ids.OrderBy(id => id.ToString("N"), StringComparer.Ordinal)
            .ToList();
}
