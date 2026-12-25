using Apia.Memory.Blobs;
using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests;

/// <summary>
/// Tests that a determinism verifying memory asks every query twice, and throws if the answers differ.
/// </summary>
public sealed class DeterminismVerifyingMemoryTests
{
    [Fact]
    public async Task Recall_Projection_Throws_WhenTheQueryAnswersDifferentlyTheSecondTime()
    {
        Assert.Contains(
            $"{new TimesAskedQuery([])}",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new VerifiedRamMemory()
                        .Recall()
                        .Projection(
                            new TimesAskedQuery([])
                        )
                )
            ).Message
        );
    }

    [Fact]
    public async Task Recall_Aggregate_Throws_WhenTheQueryAnswersDifferentlyTheSecondTime()
    {
        Assert.Contains(
            $"{new TimesAskedResultsQuery([])}",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                    await new VerifiedRamMemory()
                        .Aggregate(
                            new TimesAskedResultsQuery([])
                        ).ToListAsync()
                )
            ).Message
        );
    }

    [Fact]
    public async Task BranchRecall_Projection_Throws_WhenTheQueryAnswersDifferentlyTheSecondTime()
    {
        Assert.Contains(
            $"{new TimesAskedQuery([])}",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new VerifiedRamMemory()
                        .NewBranch()
                        .Recall()
                        .Projection(
                            new TimesAskedQuery([])
                        )
                )
            ).Message
        );
    }

    [Fact]
    public async Task BranchRecall_Aggregate_Throws_WhenTheQueryAnswersDifferentlyTheSecondTime()
    {
        Assert.Contains(
            $"{new TimesAskedResultsQuery([])}",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                    await new VerifiedRamMemory()
                        .NewBranch()
                        .Aggregate(
                            new TimesAskedResultsQuery([])
                        ).ToListAsync()
                )
            ).Message
        );
    }

    [Fact]
    public async Task Recall_Projection_Throws_WhenAWarpAnswersDifferentlyTheSecondTime()
    {
        Assert.Contains(
            $"{new PostCountQuery(Guid.Empty)}",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new DeterminismVerifyingMemory(
                        new RamMemory(
                            new EmptyWarps()
                                .With(
                                    new AskCountWarp([])
                                ),
                            new ExampleBlueprint()
                        )
                    ).Recall()
                        .Projection(
                            new PostCountQuery(Guid.Empty)
                        )
                )
            ).Message
        );
    }

    [Fact]
    public async Task Projection_IsTheWarpAnswer_WhenTheMemoryIsScoped() =>
        Assert.Equal(
            41,
            await new DeterminismVerifyingMemory(
                new RamMemory(
                    new EmptyWarps()
                        .With(
                            new GivenPostCountWarp(41)
                        ),
                    new ExampleBlueprint()
                )
            ).Scoped(
                new OwnerScopes<Post>(post => post.AuthorId, Guid.NewGuid())
            ).Recall()
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );

    [Fact]
    public async Task Recall_Projection_Throws_WhenAQueryItAsksAnswersDifferentlyTheSecondTime()
    {
        var askings = new List<int>();

        Assert.Contains(
            "AsProjectionQuery",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new VerifiedRamMemory()
                        .Recall()
                        .Projection(
                            new AsProjectionQuery<int>(recall =>
                                recall.Projection(
                                    new TimesAskedQuery(askings)
                                )
                            )
                        )
                )
            ).Message
        );
    }

    [Fact]
    public async Task Recall_Projection_Throws_WhenTheSecondAskThrows()
    {
        Assert.Contains(
            $"{new AskedAgainFailingQuery([])}",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new VerifiedRamMemory()
                        .Recall()
                        .Projection(
                            new AskedAgainFailingQuery([])
                        )
                )
            ).Message
        );
    }

    [Fact]
    public async Task Recall_Aggregate_Throws_WhenTheSecondAskThrows()
    {
        var askings = new List<int>();

        Assert.Contains(
            "AsAggregateQuery",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                    await new VerifiedRamMemory()
                        .Aggregate(
                            new AsAggregateQuery<int>(_ =>
                            {
                                askings.Add(askings.Count + 1);
                                return askings.Count == 1
                                    ? AsyncEnumerable.Repeat(1, 1)
                                    : AsyncEnumerable.Repeat(1, 1)
                                        .Select<int, int>(_ => throw new InvalidOperationException("asked again"));
                            })
                        ).ToListAsync()
                )
            ).Message
        );
    }

    [Fact]
    public async Task Recall_Projection_Throws_AsTheQueryDoes_WhenTheSecondAskIsCancelled()
    {
        var askings = new List<int>();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            new VerifiedRamMemory()
                .Recall()
                .Projection(
                    new AsProjectionQuery<int>(_ =>
                    {
                        askings.Add(askings.Count + 1);
                        return askings.Count == 1
                            ? Task.FromResult(1)
                            : Task.FromException<int>(new OperationCanceledException());
                    })
                )
        );
    }

    [Fact]
    public async Task Recall_Projection_Throws_AsTheQueryDoes_WhenTheFirstAskThrows()
    {
        Assert.Equal(
            "first ask",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new VerifiedRamMemory()
                        .Recall()
                        .Projection(
                            new AsProjectionQuery<int>(_ => throw new InvalidOperationException("first ask"))
                        )
                )
            ).Message
        );
    }

    [Fact]
    public async Task Recall_Projection_AnswersAsBefore_ForADeterministicQuery()
    {
        var author = Guid.NewGuid();
        var memory = new VerifiedRamMemory();
        var branch = memory.NewBranch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(
                    new PostCountQuery(author)
                )
        );
    }

    [Fact]
    public async Task Recall_Aggregate_AnswersAsBefore_ForADeterministicQuery()
    {
        var memory = new VerifiedRamMemory();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "a thought", 0, DateTime.UtcNow);
        var branch = memory.NewBranch();
        await branch.Save(post);
        await branch.Commit();

        Assert.Equal(
            [post],
            await memory.Aggregate(new AllPostsQuery())
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Recall_Aggregate_AnswersAsBefore_ForAQueryThatMakesNewResultsEachTime()
    {
        var memory = new VerifiedRamMemory();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "a thought", 0, DateTime.UtcNow);
        var branch = memory.NewBranch();
        await branch.Save(post);
        await branch.Commit();

        Assert.Equal(
            [post],
            await memory.Aggregate(
                new AsAggregateQuery<Post>(recall =>
                    recall.Entities<Post>()
                        .All()
                        .Select(stored => stored with { })
                )
            ).ToListAsync()
        );
    }

    [Fact]
    public async Task Recall_Aggregate_AnswersAsBefore_ForAQueryThatGivesItsResultsInAnotherOrderTheSecondTime()
    {
        var askings = new List<int>();

        Assert.Equal(
            [1, 2],
            await new VerifiedRamMemory()
                .Aggregate(
                    new AsAggregateQuery<int>(_ =>
                    {
                        askings.Add(askings.Count + 1);
                        return (askings.Count == 1 ? new[] { 1, 2 } : new[] { 2, 1 })
                            .ToAsyncEnumerable();
                    })
                ).ToListAsync()
        );
    }

    [Fact]
    public async Task BranchRecall_Projection_AnswersWithTheStagedChanges_ForADeterministicQuery()
    {
        var author = Guid.NewGuid();
        var branch = new VerifiedRamMemory()
            .NewBranch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );

        Assert.Equal(
            1,
            await branch.Recall()
                .Projection(
                    new PostCountQuery(author)
                )
        );
    }

    [Fact]
    public async Task Recall_Aggregate_AnswersAsBefore_ForAnAnswerThatShowsNoValues()
    {
        var memory = new VerifiedRamMemory();
        var branch = memory.NewBranch();
        await branch.Save<IBlob<Poster>>(
            new AsBlob<Poster>(
                new Poster(Guid.NewGuid(), "Night"),
                new GivenContent(
                    new MemoryStream([1])
                )
            )
        );
        await branch.Commit();

        Assert.Single(
            await memory.Aggregate(
                new AsAggregateQuery<IBlob<Poster>>(recall =>
                    recall.Entities<IBlob<Poster>>()
                        .All()
                )
            ).ToListAsync()
        );
    }

    [Fact]
    public async Task Recall_Projection_AsksEachQueryTwice()
    {
        var askings = new List<int>();

        await new VerifiedRamMemory()
            .Recall()
            .Projection(
                new AsProjectionQuery<int>(async recall =>
                {
                    askings.Add(askings.Count + 1);
                    return await recall.Entities<Post>()
                        .All()
                        .CountAsync();
                })
            );

        Assert.Equal([1, 2], askings);
    }

    [Fact]
    public async Task BranchRecall_Projection_AsksEachQueryTwice()
    {
        var askings = new List<int>();

        await new VerifiedRamMemory()
            .NewBranch()
            .Recall()
            .Projection(
                new AsProjectionQuery<int>(async recall =>
                {
                    askings.Add(askings.Count + 1);
                    return await recall.Entities<Post>()
                        .All()
                        .CountAsync();
                })
            );

        Assert.Equal([1, 2], askings);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public async Task Recall_Projection_AsksANestedQueryTwice_HoweverDeepItIsNested(int depth)
    {
        var askings = new List<int>();

        await new VerifiedRamMemory()
            .Recall()
            .Projection(
                new NestedAskingQuery(depth, askings)
            );

        Assert.Equal([1, 2], askings);
    }

    [Fact]
    public async Task Branch_Commit_NamesAChangedQueryOnce_WhenItWasAskedOnce()
    {
        var author = Guid.NewGuid();
        var memory = new VerifiedRamMemory();
        var branch = memory.NewBranch();
        await branch.Recall()
            .Projection(
                new PostCountQuery(author)
            );
        var overtaking = memory.NewBranch();
        await overtaking.Save(
            new Post(Guid.NewGuid(), author, "overtaking", 0, DateTime.UtcNow)
        );
        await overtaking.Commit();

        Assert.Single(
            await branch.Commit()
                .Match(_ => [], stale => stale.Answers)
        );
    }

    [Fact]
    public async Task Recall_Projection_AnswersTheFirstAnswer_WhenAnotherBranchCommitsBetweenTheAsks()
    {
        var author = Guid.NewGuid();
        var memory = new VerifiedRamMemory();

        Assert.Equal(
            0,
            await memory.Recall()
                .Projection(
                    new AskReportingCountQuery(
                        author,
                        [],
                        async asked =>
                        {
                            if (asked == 1)
                            {
                                var meddlingBranch = memory.NewBranch();
                                await meddlingBranch.Save(
                                    new Post(Guid.NewGuid(), author, "meddling", 0, DateTime.UtcNow)
                                );
                                await meddlingBranch.Commit();
                            }
                        }
                    )
                )
        );
    }

    [Fact]
    public async Task BranchRecall_Projection_AnswersTheFirstAnswer_WhenTheBranchStagesASaveBetweenTheAsks()
    {
        var author = Guid.NewGuid();
        var branch = new VerifiedRamMemory()
            .NewBranch();

        Assert.Equal(
            0,
            await branch.Recall()
                .Projection(
                    new AskReportingCountQuery(
                        author,
                        [],
                        async asked =>
                        {
                            if (asked == 1)
                                await branch.Save(
                                    new Post(Guid.NewGuid(), author, "staged meanwhile", 0, DateTime.UtcNow)
                                );
                        }
                    )
                )
        );
    }

    [Fact]
    public async Task BranchRecall_Projection_AnswersTheFirstAnswer_WhenTheBranchStagesADeleteBetweenTheAsks()
    {
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "planted", 0, DateTime.UtcNow);
        var memory = new VerifiedRamMemory();
        var planting = memory.NewBranch();
        await planting.Save(post);
        await planting.Commit();
        var branch = memory.NewBranch();

        Assert.Equal(
            1,
            await branch.Recall()
                .Projection(
                    new AskReportingCountQuery(
                        post.AuthorId,
                        [],
                        async asked =>
                        {
                            if (asked == 1)
                                await branch.Delete<Post>(post.PostId);
                        }
                    )
                )
        );
    }

    [Fact]
    public async Task Recall_Projection_AnswersTheFirstAnswer_WhenTheSecondAskThrowsAfterACommit()
    {
        var memory = new VerifiedRamMemory();
        var askings = 0;

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(
                    new AsProjectionQuery<int>(async _ =>
                    {
                        if (++askings == 2)
                            throw new InvalidOperationException("gone");
                        await memory.NewBranch()
                            .Commit();
                        return askings;
                    })
                )
        );
    }

    [Fact]
    public async Task Recall_Projection_Throws_WhenNothingIsWrittenSinceAnEarlierCommit()
    {
        var memory = new VerifiedRamMemory();
        await memory.NewBranch()
            .Commit();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            memory.Recall()
                .Projection(
                    new TimesAskedQuery([])
                )
        );
    }

    [Fact]
    public async Task Recall_Projection_AnswersTheFirstAnswer_WhenBothAreEqualByAnEqualityOfTheirOwn()
    {
        var titles = new Queue<string>(["Dawn", "DAWN"]);

        Assert.Equal(
            "Dawn",
            (
                await new VerifiedRamMemory()
                    .Recall()
                    .Projection(
                        new AsProjectionQuery<CaselessTitle>(_ =>
                            Task.FromResult(
                                new CaselessTitle(
                                    titles.Dequeue()
                                )
                            )
                        )
                    )
            ).Title
        );
    }
}
