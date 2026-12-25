using System.Collections.Concurrent;
using Apia.Memory;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class WarpedAnswerComparisonTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheQuery_WhenTheAnswerOfAProjectionsWarpChanged(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new MemoryWideCountWarp(memory)
                ),
            memory
        ).NewBranch();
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
                    _ => Array.Empty<ChangedAnswer>(),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheQuery_WhenTheAnswerOfAnAggregatesWarpChanged(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var askingBranch = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new MemoryWidePostsWarp(memory)
                ),
            memory
        ).NewBranch();
        await askingBranch.Aggregate(new AllPostsQuery())
            .ToListAsync();
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(Guid.NewGuid(), "Ada")
        );

        Assert.Equal(
            new[] { new ChangedAnswer($"{new AllPostsQuery()}") },
            await askingBranch.Commit()
                .Match(
                    _ => Array.Empty<ChangedAnswer>(),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheQuery_WhenTheAnswerOfAWarpThatReadsItsRecallChanged(IFreshMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps()
                .With(new ConditionedPostCountWarp())
        );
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
                    _ => Array.Empty<ChangedAnswer>(),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenTheAnswerOfAWarpChangedWithinTheScope(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = new ScopedMemory(
            memory,
            new EmptyWarps()
                .With(
                    new MemoryWidePostsWarp(memory)
                ),
            new JoinedScopes(
                new OwnerScopes<Post>(post => post.AuthorId, author),
                // The branch saves a user as well.
                new EntityScopes<User>(
                    new UnrestrictedScope<User>()
                )
            )
        ).NewBranch();
        await askingBranch.Aggregate(new AllPostsQuery())
            .ToListAsync();
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.IsType<Stale>(
            (await askingBranch.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAnotherBranchWroteOutsideTheScope(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = new ScopedMemory(
            memory,
            new EmptyWarps()
                .With(
                    new MemoryWidePostsWarp(memory)
                ),
            new JoinedScopes(
                new OwnerScopes<Post>(post => post.AuthorId, author),
                // The branch saves a user as well.
                new EntityScopes<User>(
                    new UnrestrictedScope<User>()
                )
            )
        ).NewBranch();
        await askingBranch.Aggregate(new AllPostsQuery())
            .ToListAsync();
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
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
    public async Task Commit_ReportsCommitted_WhenAnotherBranchsWriteLeftTheAnswerOfAWarpAsItWas(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new MemoryWideCountWarp(memory)
                ),
            memory
        ).NewBranch();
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

        Assert.IsType<Committed>(
            (await askingBranch.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenTheBranchStagedAnEntityItsWarpCounts(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new MemoryWideCountWarp(memory)
                ),
            memory
        ).NewBranch();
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
            new Post(Guid.NewGuid(), author, "counted from now on", 0, DateTime.UtcNow)
        );

        Assert.IsType<Committed>(
            (await askingBranch.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAWarpAnsweredWithResultsThatAreNoEntities(IFreshMemories memories)
    {
        var user = new User(Guid.NewGuid(), "Ada");
        var askingBranch = memories.Memory(
            new EmptyWarps()
                .With(new BlankUserFeedWarp())
        ).NewBranch();
        await askingBranch
            .Aggregate(
                new UserFeedQuery(user.UserId, 3)
            ).ToListAsync();
        await askingBranch.Save(user);

        Assert.IsType<Committed>(
            (await askingBranch.Commit())
                .Value
        );
    }
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenTheAnswerOfAWarpChangedAfterARemovalUnderAnIdOfAllZeroes(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new MemoryWideCountWarp(memory)
                ),
            memory
        ).NewBranch();
        await askingBranch.Delete<Post>(Guid.Empty);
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

        Assert.IsType<Stale>(
            (await askingBranch.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenAPostWasStoredWhileTheWarpOfAProjectionAnswered(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var overtakingPosts = new ConcurrentQueue<Post>();
        var warpedMemory = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new OvertakenPostCountWarp(memory, overtakingPosts)
                ),
            memory
        );
        // The memory has answered the query before, so it knows that its warp reads posts.
        await warpedMemory.NewBranch()
            .Recall()
            .Projection(
                new PostCountQuery(author)
            );
        overtakingPosts.Enqueue(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        var askingBranch = warpedMemory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new PostCountQuery(author)
            );
        await askingBranch.Save(
            new Measurement(Guid.NewGuid(), 1)
        );

        Assert.Contains(
            new ChangedAnswer($"{new PostCountQuery(author)}"),
            await askingBranch.Commit()
                .Match(
                    _ => Array.Empty<ChangedAnswer>(),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenAPostWasStoredWhileTheWarpAnsweredAndAnotherQuestionIsAskedAgain(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var overtakingPosts = new ConcurrentQueue<Post>();
        var warpedMemory = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new OvertakenPostCountWarp(memory, overtakingPosts)
                ),
            memory
        );
        // The memory has answered the query before, so it knows that its warp reads posts.
        await warpedMemory.NewBranch()
            .Recall()
            .Projection(
                new PostCountQuery(author)
            );
        overtakingPosts.Enqueue(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        var askingBranch = warpedMemory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new PostCountQuery(author)
            );
        await askingBranch.Recall()
            .Projection(
                new CountQuery<User>(user => user.Username == "Ada")
            );
        await new Seed<User>(
            new User(Guid.NewGuid(), "Ralph")
        ).Plant(memory);
        await askingBranch.Save(
            new Measurement(Guid.NewGuid(), 1)
        );

        Assert.Contains(
            new ChangedAnswer($"{new PostCountQuery(author)}"),
            await askingBranch.Commit()
                .Match(
                    _ => Array.Empty<ChangedAnswer>(),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenAPostWasStoredWhileTheWarpOfAnAggregateAnswered(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var overtakingPosts = new ConcurrentQueue<Post>();
        var warpedMemory = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new OvertakenPostsWarp(memory, overtakingPosts)
                ),
            memory
        );
        // The memory has answered the query before, so it knows that its warp reads posts.
        await warpedMemory.NewBranch()
            .Aggregate(new AllPostsQuery())
            .ToListAsync();
        overtakingPosts.Enqueue(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        var askingBranch = warpedMemory.NewBranch();
        await askingBranch.Aggregate(new AllPostsQuery())
            .ToListAsync();
        await askingBranch.Save(
            new Measurement(Guid.NewGuid(), 1)
        );

        Assert.Contains(
            new ChangedAnswer($"{new AllPostsQuery()}"),
            await askingBranch.Commit()
                .Match(
                    _ => Array.Empty<ChangedAnswer>(),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_GivesTheCurrentCount_WhenAPostWasStoredWhileItsWarpFirstAnswered(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();

        Assert.Equal(
            1,
            await new WarpedMemory(
                new EmptyWarps()
                    .With(
                        new OvertakenPostCountWarp(
                            memory,
                            new ConcurrentQueue<Post>(
                                [new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)]
                            )
                        )
                    ),
                memory
            ).NewBranch()
                .Recall()
                .Projection(
                    new PostCountQuery(author)
                )
        );
    }

    [Fact]
    public async Task Projection_GivesTheCurrentCount_WhenItsWarpFirstAnswersBesideOneThatReadsNothing()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var author = Guid.NewGuid();
        var warpedMemories = new List<IMemory>();
        var interruptions = 0;
        warpedMemories.Add(
            new WarpedMemory(
                new EmptyWarps()
                    .With(
                        new InterruptedPostCountWarp(
                            memory,
                            async () =>
                            {
                                // While the first count runs, a branch asks for an author of whom the warp reads nothing.
                                if (++interruptions == 1)
                                {
                                    await warpedMemories[0].NewBranch()
                                        .Recall()
                                        .Projection(
                                            new PostCountQuery(Guid.Empty)
                                        );
                                    await new Seed<Post>(
                                        new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
                                    ).Plant(memory);
                                }
                            }
                        )
                    ),
                memory
            )
        );

        Assert.Equal(
            1,
            await warpedMemories[0].NewBranch()
                .Recall()
                .Projection(
                    new PostCountQuery(author)
                )
        );
    }

    [Fact]
    public async Task Commit_ReportsStale_WhenAPostWasStoredAfterAWarpFailedAndTheQueryAnsweredWithoutIt()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var author = Guid.NewGuid();
        var failures = new Queue<Exception>([new TimeoutException()]);
        var warpedMemory = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new InterruptedPostCountWarp(
                        memory,
                        () => failures.Count > 0 ? Task.FromException(failures.Peek()) : Task.CompletedTask
                    )
                ),
            memory
        );
        // The memory knows the warp from an author of whom it reads nothing.
        await warpedMemory.NewBranch()
            .Recall()
            .Projection(
                new PostCountQuery(Guid.Empty)
            );
        var askingBranch = warpedMemory.NewBranch();
        await askingBranch.Recall()
            .Projection(
                new AsProjectionQuery<int>(async recall =>
                {
                    var count = 0;
                    try
                    {
                        count = await recall.Projection(
                            new PostCountQuery(author)
                        );
                    }
                    catch (TimeoutException)
                    {
                        count = 0;
                    }
                    return count;
                })
            );
        failures.Clear();
        await new Seed<Post>(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        ).Plant(memory);
        await askingBranch.Save(
            new Measurement(Guid.NewGuid(), 1)
        );

        Assert.IsType<Stale>(
            (await askingBranch.Commit()).Value
        );
    }

    [Fact]
    public async Task Projection_AsksItsWarpOnce_WhenAScopedMemoryAnsweredTheQueryBefore()
    {
        var askings = new List<int>();
        var memory = new WarpedMemory(
            new EmptyWarps()
                .With(new AskCountWarp(askings)),
            new RamMemory(new ExampleBlueprint())
        );
        await memory.Scoped(new EmptyScopes())
            .NewBranch()
            .Recall()
            .Projection(
                new PostCountQuery(Guid.NewGuid())
            );
        askings.Clear();
        await memory.Scoped(new EmptyScopes())
            .NewBranch()
            .Recall()
            .Projection(
                new PostCountQuery(Guid.NewGuid())
            );

        Assert.Single(askings);
    }
}
