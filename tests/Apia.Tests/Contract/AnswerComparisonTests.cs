using Apia.Memory.Blobs;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using OneOf;
using Xunit;

namespace Apia.Tests.Contract;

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
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new PostCountQuery(author)
            );
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.Equal(
            new[] { new ChangedAnswer($"{new PostCountQuery(author)}") },
            await askingBranch.Commit()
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
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(author);
        await seedingBranch.Commit();
        var askingBranch = memory.NewBranch();
        await askingBranch
            .Aggregate(
                new UserFeedQuery(author.UserId, 10)
            ).ToListAsync();
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), author.UserId, "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new Measurement(Guid.NewGuid(), 1)
        );

        Assert.Equal(
            new[] { new ChangedAnswer($"{new UserFeedQuery(author.UserId, 10)}") },
            await askingBranch.Commit()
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
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var streamingBranch = memory.NewBranch();
        await streamingBranch.Entities<User>()
            .All()
            .ToListAsync();
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(user with { Username = "Ralph" });
        await meddlingBranch.Commit();
        await streamingBranch.Save(
            new Post(Guid.NewGuid(), user.UserId, "a thought", 0, DateTime.UtcNow)
        );

        Assert.Equal(
            new[] { new ChangedAnswer("AllEntitiesQuery { Entity = Apia.Tests.Entities.User }") },
            await streamingBranch.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenAnotherBranchAddedAnEntityToThoseTheBranchRead(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var streamingBranch = memory.NewBranch();
        await streamingBranch.Entities<User>()
            .All()
            .ToListAsync();
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(
            new User(Guid.NewGuid(), "Ralph")
        );
        await meddlingBranch.Commit();
        await streamingBranch.Save(
            new User(Guid.NewGuid(), "Bart")
        );

        Assert.True(
            await streamingBranch.Commit()
                .Match(_ => false, stale => true)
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
        var askingBranch = memory.NewBranch();
        await askingBranch.Entities<Post>()
            .Matching(post => post.AuthorId == author)
            .ToListAsync();
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.StartsWith(
            "MatchingEntitiesQuery { Entity = Apia.Tests.Entities.Post, Conditions = [post => (post.AuthorId == ",
            await askingBranch.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Answers.Single().Query
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenTheBranchStagedOneOfTheEntitiesItCounted(IFreshMemories memories)
    {
        var author = Guid.NewGuid();
        var booking = memories.Memory(new EmptyWarps())
            .NewBranch();
        await booking.Recall()
            .Projection(
                new PostCountQuery(author)
            );
        await booking.Save(
            new Post(Guid.NewGuid(), author, "booked", 0, DateTime.UtcNow)
        );

        Assert.True(
            await booking.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenACountedEntityWasWrittenElsewhereBesideTheBranchsOwnEntity(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var booking = memory.NewBranch();
        await booking.Recall()
            .Projection(
                new PostCountQuery(author)
            );
        await booking.Save(
            new Post(Guid.NewGuid(), author, "booked", 0, DateTime.UtcNow)
        );
        var otherBranch = memory.NewBranch();
        await otherBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await otherBranch.Commit();

        Assert.True(
            await booking.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAnotherBranchsWriteLeftTheAnswerAsItWas(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new PostCountQuery(author)
            );
        var otherBranch = memory.NewBranch();
        await otherBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await otherBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.True(
            await askingBranch.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenTheAnswerChangedAndChangedBack(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var post = new Post(Guid.NewGuid(), author, "fleeting", 0, DateTime.UtcNow);
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new PostCountQuery(author)
            );
        var addingBranch = memory.NewBranch();
        await addingBranch.Save(post);
        await addingBranch.Commit();
        var removingBranch = memory.NewBranch();
        await removingBranch.Delete<Post>(post.PostId);
        await removingBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.True(
            await askingBranch.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAnAnswerHoldingACollectionStayedAsItWas(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(
            new Post(Guid.NewGuid(), author, "first", 0, DateTime.UtcNow)
        );
        await seedingBranch.Save(
            new Post(Guid.NewGuid(), author, "second", 0, DateTime.UtcNow)
        );
        await seedingBranch.Commit();
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new AuthoredPostIdsQuery(author)
            );
        var otherBranch = memory.NewBranch();
        await otherBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await otherBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.True(
            await askingBranch.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenTheBranchStreamedAllEntitiesAndNothingWroteOneSince(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await seedingBranch.Commit();
        var streamingBranch = memory.NewBranch();
        await streamingBranch.Entities<User>()
            .All()
            .ToListAsync();
        var otherBranch = memory.NewBranch();
        await otherBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "a thought", 0, DateTime.UtcNow)
        );
        await otherBranch.Commit();
        await streamingBranch.Save(
            new User(Guid.NewGuid(), "Bart")
        );

        Assert.True(
            await streamingBranch.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenAnotherBranchReplacedABlobOfAReadStream(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var id = Guid.NewGuid();
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Night"),
                new GivenContent(new MemoryStream())
            )
        );
        await seedingBranch.Commit();
        var askingBranch = memory.NewBranch();
        await askingBranch
            .Entities<IBlob<Poster>>()
            .All()
            .ToListAsync();
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(id, "Day"),
                new GivenContent(new MemoryStream())
            )
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(Guid.NewGuid(), "Ada")
        );

        Assert.IsType<Stale>(
            (await askingBranch.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_Commits_WhenAnAnswerOfSeveralOutcomesStands(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var sought = Guid.NewGuid();
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new AsProjectionQuery<OneOf<Post, NotFound>>(recall =>
                    recall.Entities<Post>()
                        .Entity(sought)
                )
            );
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UnixEpoch)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(Guid.NewGuid(), "Ada")
        );

        Assert.IsType<Committed>(
            (await askingBranch.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenAnAnswerOfSeveralOutcomesChanged(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var sought = Guid.NewGuid();
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new AsProjectionQuery<OneOf<Post, NotFound>>(recall =>
                    recall.Entities<Post>()
                        .Entity(sought)
                )
            );
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(
            new Post(sought, Guid.NewGuid(), "arrived", 0, DateTime.UnixEpoch)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(Guid.NewGuid(), "Ada")
        );

        Assert.IsType<Stale>(
            (await askingBranch.Commit())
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
        var askingBranch = memory.Scoped(
            new JoinedScopes(
                new AuthorScopes(author),
                // The branch saves a user as well.
                new EntityScopes<User>(
                    new UnrestrictedScope<User>()
                )
            )
        ).NewBranch();
        await askingBranch
            .Aggregate(new AllPostsQuery())
            .ToListAsync();
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.IsType<Committed>(
            (await askingBranch.Commit())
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
        var askingBranch = memory.Scoped(
            new JoinedScopes(
                new AuthorScopes(author),
                // The branch saves a user as well.
                new EntityScopes<User>(
                    new UnrestrictedScope<User>()
                )
            )
        ).NewBranch();
        await askingBranch
            .Aggregate(new AllPostsQuery())
            .ToListAsync();
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.Equal(
            new[] { new ChangedAnswer($"{new AllPostsQuery()}") },
            await askingBranch.Commit()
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
        var askingBranch = memory.NewBranch();
        await Task.WhenAll(
            authors.Select(author =>
                Task.Run(() =>
                    askingBranch.Recall()
                        .Projection(
                            new PostCountQuery(author)
                        )
                )
            )
        );
        var meddlingBranch = memory.NewBranch();
        foreach (var author in authors)
            await meddlingBranch.Save(
                new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
            );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(Guid.NewGuid(), "Ada")
        );

        Assert.Equal(
            authors.Count,
            await askingBranch.Commit()
                .Match(_ => 0, stale => stale.Answers.Count)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheEntity_WhenAnAnswerChangedBesideIt(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var askingBranch = memory.NewBranch();
        await askingBranch.Entities<User>()
            .Entity(user.UserId);
        await askingBranch.Recall()
            .Projection(
                new PostCountQuery(user.UserId)
            );
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(user);
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), user.UserId, "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new Measurement(Guid.NewGuid(), 1)
        );

        Assert.Equal(
            new[] { new Changed(typeof(User), user.UserId) },
            await askingBranch.Commit()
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
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await seedingBranch.Commit();
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new AsProjectionQuery<User>(async recall =>
                    await recall.Entities<User>()
                        .Matching(user => user.Username == "Ada")
                        .SingleAsync()
                )
            );
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new Measurement(Guid.NewGuid(), 1)
        );

        Assert.IsType<Stale>(
            (await askingBranch.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenItsOwnSaveMakesUpForAnEntityGoneFromTheAnswer(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var countedPost = new Post(Guid.NewGuid(), author, "counted", 0, DateTime.UnixEpoch);
        var saved = new Post(Guid.NewGuid(), author, "saved", 0, DateTime.UnixEpoch);
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(countedPost);
        await seedingBranch.Commit();
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new AsProjectionQuery<int>(async recall =>
                {
                    var count = await recall.Entities<Post>()
                        .Matching(post => post.AuthorId == author)
                        .CountAsync();
                    // Another task saves this before the query has answered.
                    await askingBranch.Save(saved);
                    return count;
                })
            );
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Delete<Post>(countedPost.PostId);
        await meddlingBranch.Commit();

        Assert.IsType<Stale>(
            (await askingBranch.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAnEntityTheQueryReadByIdChangedBack(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new AsProjectionQuery<OneOf<User, NotFound>>(recall =>
                    recall.Entities<User>()
                        .Entity(user.UserId)
                )
            );
        var renamingBranch = memory.NewBranch();
        await renamingBranch.Save(user with { Username = "Ralph" });
        await renamingBranch.Commit();
        var restoringBranch = memory.NewBranch();
        await restoringBranch.Save(user);
        await restoringBranch.Commit();
        await askingBranch.Save(
            new Measurement(Guid.NewGuid(), 1)
        );

        Assert.IsType<Committed>(
            (await askingBranch.Commit())
                .Value
        );
    }
    [Fact]
    public async Task Commit_ReportsStale_WhenTheAnswerToAQueryAskedAfterASaveChanged()
    {
        var memory = new FreshRamMemories()
            .Memory(new EmptyWarps());
        var outcomes = new List<object>();
        // Each branch renews one of 64 revisions at random, so in about one round of 64 both renew the same one.
        foreach (var round in Enumerable.Range(0, 640))
        {
            var author = Guid.NewGuid();
            var askingBranch = memory.NewBranch();
            await askingBranch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"round-{round}", 0, DateTime.UtcNow)
            );
            await askingBranch.Recall()
                .Projection(
                    new PostCountQuery(author)
                );
            var meddlingBranch = memory.NewBranch();
            await meddlingBranch.Save(
                new Post(Guid.NewGuid(), author, $"round-{round}", 0, DateTime.UtcNow)
            );
            await meddlingBranch.Commit();
            outcomes.Add(
                (await askingBranch.Commit())
                    .Value
            );
        }

        Assert.All(outcomes, outcome => Assert.IsType<Stale>(outcome));
    }

    [Fact]
    public async Task Commit_ReportsStale_WhenTheAnswerChangedWhileTheQueryWasAskedAgain()
    {
        var memory = new FreshRamMemories()
            .Memory(new EmptyWarps());
        var outcomes = new List<object>();
        // Each branch renews one of 64 revisions at random, so in about one round of 64 both renew the same one.
        foreach (var round in Enumerable.Range(0, 640))
        {
            var author = Guid.NewGuid();
            var answerCount = 0;
            var askingBranch = memory.NewBranch();
            await askingBranch.Recall()
                .Projection(
                    new AsProjectionQuery<int>(async recall =>
                    {
                        var postCount = await new PostCountQuery(author)
                            .Result(recall);
                        var overtakingBranch = memory.NewBranch();
                        // The post of another branch, which is stored after the query was asked a second time.
                        if (++answerCount == 2)
                            await overtakingBranch.Save(
                                new Post(Guid.NewGuid(), author, $"round-{round}", 0, DateTime.UtcNow)
                            );
                        await overtakingBranch.Commit();
                        return postCount;
                    })
                );
            await askingBranch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"round-{round}", 0, DateTime.UtcNow)
            );
            var meddlingBranch = memory.NewBranch();
            await meddlingBranch.Save(
                new Post(Guid.NewGuid(), Guid.NewGuid(), $"round-{round}", 0, DateTime.UtcNow)
            );
            await meddlingBranch.Commit();
            outcomes.Add(
                (await askingBranch.Commit())
                    .Value
            );
        }

        Assert.All(outcomes, outcome => Assert.IsType<Stale>(outcome));
    }

    [Fact]
    public async Task Commit_ReportsStale_WhenAnUnaffectedAnswerChangedWhileAnotherQuestionWasAskedAgain()
    {
        // The query counts how often it is asked, so the memory must not ask it twice to verify it.
        var memory = new RamMemory(new ExampleBlueprint());
        var author = Guid.NewGuid();
        var answerCount = 0;
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new PostCountQuery(author)
            );
        await askingBranch.Recall()
            .Projection(
                new AsProjectionQuery<int>(async recall =>
                {
                    // The second time, another branch stores a post first, and this query then reads the posts too.
                    if (++answerCount == 2)
                    {
                        await new Seed<Post>(
                            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
                        ).Plant(memory);
                        await recall.Entities<Post>()
                            .Entity(author);
                    }
                    return await new CountQuery<User>(user => user.Username == "Ada")
                        .Result(recall);
                })
            );
        await askingBranch.Save(
            new Measurement(Guid.NewGuid(), 1)
        );
        await new Seed<User>(
            new User(Guid.NewGuid(), "Ralph")
        ).Plant(memory);

        Assert.Equal(
            new[] { new ChangedAnswer($"{new PostCountQuery(author)}") },
            await askingBranch.Commit()
                .Match(
                    _ => throw new InvalidOperationException("Committed"),
                    stale => stale.Answers
                )
        );
    }

    [Fact]
    public async Task Commit_ReportsStale_WhenAQuestionAskedAgainReadAnotherEntityThatThenChanged()
    {
        // The query counts how often it is asked, so the memory must not ask it twice to verify it.
        var memory = new RamMemory(new ExampleBlueprint());
        var author = Guid.NewGuid();
        var answerCount = 0;
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new AsProjectionQuery<int>(async recall =>
                {
                    var userCount = await new CountQuery<User>(user => user.Username == "Ada")
                        .Result(recall);
                    var postCount = ++answerCount == 1
                        ? 0
                        : await new PostCountQuery(author)
                            .Result(recall);
                    // The post of another branch, which is stored after this query read the posts for the first time.
                    if (answerCount == 2)
                        await new Seed<Post>(
                            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
                        ).Plant(memory);
                    return userCount + postCount;
                })
            );
        await askingBranch.Save(
            new Measurement(Guid.NewGuid(), 1)
        );
        await new Seed<User>(
            new User(Guid.NewGuid(), "Ralph")
        ).Plant(memory);

        Assert.IsType<Stale>(
            (await askingBranch.Commit()).Value
        );
    }

    [Fact]
    public async Task Commit_ReportsStale_WhenAnEntityFirstReadAtTheCommitChangedUnderTheRevisionTheBranchRenews()
    {
        // The query counts how often it is asked, so the memory must not ask it twice to verify it.
        var memory = new RamMemory(new ExampleBlueprint());
        var author = Guid.NewGuid();
        var answerCount = 0;
        var revisionCount = new RevisionIds().Count;
        var askingBranch = memory.NewBranch();
        // Asks for a stream of posts that it never reads.
        await askingBranch.Recall()
            .Projection(
                new AsProjectionQuery<bool>(recall =>
                {
                    recall.Entities<Post>()
                        .All();
                    return Task.FromResult(true);
                })
            );
        await askingBranch.Recall()
            .Projection(
                new AsProjectionQuery<int>(async recall =>
                {
                    var userCount = await new CountQuery<User>(user => user.Username == "Ada")
                        .Result(recall);
                    var postCount = ++answerCount == 1
                        ? 0
                        : await new PostCountQuery(author)
                            .Result(recall);
                    // The branches take the revisions in turn, so the last one here renews that of the asking branch.
                    foreach (var turn in Enumerable.Range(1, answerCount == 2 ? revisionCount : 0))
                        await (
                            turn == revisionCount
                                ? new Seed<Post>(
                                    new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
                                ).Plant(memory)
                                : new Seed<Measurement>(
                                    new Measurement(Guid.NewGuid(), turn)
                                ).Plant(memory)
                        );
                    return userCount + postCount;
                })
            );
        await askingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "another thought", 0, DateTime.UtcNow)
        );
        await new Seed<User>(
            new User(Guid.NewGuid(), "Ralph")
        ).Plant(memory);

        Assert.IsType<Stale>(
            (await askingBranch.Commit()).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenOnlyAnIgnoredMemberOfTheAnswerChanged(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new AuthorPopularityQuery(author)
            );
        var otherBranch = memory.NewBranch();
        await otherBranch.Save(
            new Post(Guid.NewGuid(), author, "a liked thought", 3, DateTime.UtcNow)
        );
        await otherBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.True(
            await askingBranch.Commit()
                .Match(_ => false, stale => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAnIgnoredMemberOfTheAnswerStayedAsItWas(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new AuthorPopularityQuery(author)
            );
        var otherBranch = memory.NewBranch();
        await otherBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "a liked thought", 3, DateTime.UtcNow)
        );
        await otherBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.True(
            await askingBranch.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenTheAnswerStayedEqualByAnEqualityOfItsOwn(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new LikeLevelQuery()
            );
        var otherBranch = memory.NewBranch();
        await otherBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "a liked thought", 3, DateTime.UtcNow)
        );
        await otherBranch.Commit();
        await askingBranch.Save(
            new User(Guid.NewGuid(), "Ada")
        );

        Assert.True(
            await askingBranch.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenTheAnswerChangedByAnEqualityOfItsOwn(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var askingBranch = memory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new LikeLevelQuery()
            );
        var otherBranch = memory.NewBranch();
        await otherBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "a liked thought", 30, DateTime.UtcNow)
        );
        await otherBranch.Commit();
        await askingBranch.Save(
            new User(Guid.NewGuid(), "Ada")
        );

        Assert.True(
            await askingBranch.Commit()
                .Match(_ => false, stale => true)
        );
    }
}
