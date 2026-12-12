using Apia.Memory.Blobs;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Ram;

/// <summary>A Ram memory asks the first query of each kind twice, and throws where the two answers differ.</summary>
public sealed class RamMemoryTests
{
    [Fact]
    public async Task Recall_Projection_Throws_WhenTheQueryAnswersDifferentlyTheSecondTime()
    {
        Assert.Contains(
            $"{new TimesAskedQuery([])}",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new RamMemory(new ExampleBlueprint())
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
                    await new RamMemory(new ExampleBlueprint())
                        .Aggregate(
                            new TimesAskedResultsQuery([])
                        )
                        .ToListAsync()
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
                    new RamMemory(new ExampleBlueprint())
                        .Branches()
                        .Branch()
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
                    await new RamMemory(new ExampleBlueprint())
                        .Branches()
                        .Branch()
                        .Aggregate(
                            new TimesAskedResultsQuery([])
                        )
                        .ToListAsync()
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
                    new RamMemory(
                        new EmptyWarps()
                            .With(
                                new TimesAskedPostCountWarp([])
                            ),
                        new ExampleBlueprint()
                    )
                        .Projection(
                            new PostCountQuery(Guid.Empty)
                        )
                )
            ).Message
        );
    }

    [Fact]
    public async Task Recall_Projection_Throws_WhenAQueryItAsksAnswersDifferentlyTheSecondTime()
    {
        var askings = new List<int>();

        Assert.Contains(
            "AsProjectionQuery",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new RamMemory(new ExampleBlueprint())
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
                    new RamMemory(new ExampleBlueprint())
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
                    await new RamMemory(new ExampleBlueprint())
                        .Aggregate(
                            new AsAggregateQuery<int>(_ =>
                            {
                                askings.Add(askings.Count + 1);
                                return askings.Count == 1
                                    ? AsyncEnumerable.Repeat(1, 1)
                                    : AsyncEnumerable.Repeat(1, 1)
                                        .Select<int, int>(_ => throw new InvalidOperationException("asked again"));
                            })
                        )
                        .ToListAsync()
                )
            ).Message
        );
    }

    [Fact]
    public async Task Recall_Projection_Throws_AsTheQueryDoes_WhenTheSecondAskIsCancelled()
    {
        var askings = new List<int>();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            new RamMemory(new ExampleBlueprint())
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
    public async Task BranchRecall_Projection_AsksBothTimesOfTheSameStagedChanges_WhenTheBranchStagesAnotherSaveBetweenTheAsks()
    {
        var author = Guid.NewGuid();
        var askings = new List<int>();
        var branch = new RamMemory(new ExampleBlueprint())
            .Branches()
            .Branch();

        await branch.Projection(
            new AskReportingPostCountQuery(
                author,
                askings,
                async asked =>
                {
                    if (asked == 1)
                        await branch.Save(
                            new Post(Guid.NewGuid(), author, "staged meanwhile", 0, DateTime.UtcNow)
                        );
                }
            )
        );

        Assert.Equal([1, 2], askings);
    }

    [Fact]
    public async Task Recall_Projection_Throws_AsTheQueryDoes_WhenTheFirstAskThrows()
    {
        Assert.Equal(
            "first ask",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new RamMemory(new ExampleBlueprint())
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
        var memory = new RamMemory(new ExampleBlueprint());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            1,
            await memory.Projection(
                new PostCountQuery(author)
            )
        );
    }

    [Fact]
    public async Task Recall_Aggregate_AnswersAsBefore_ForADeterministicQuery()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "a thought", 0, DateTime.UtcNow);
        var branch = memory.Branches()
            .Branch();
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
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "a thought", 0, DateTime.UtcNow);
        var branch = memory.Branches()
            .Branch();
        await branch.Save(post);
        await branch.Commit();

        Assert.Equal(
            [post],
            await memory.Aggregate(
                new AsAggregateQuery<Post>(recall =>
                    recall.All<Post>()
                        .Select(stored => stored with { })
                )
            )
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Recall_Aggregate_AnswersAsBefore_ForAQueryThatGivesItsResultsInAnotherOrderTheSecondTime()
    {
        var askings = new List<int>();

        Assert.Equal(
            [1, 2],
            await new RamMemory(new ExampleBlueprint())
                .Aggregate(
                    new AsAggregateQuery<int>(_ =>
                    {
                        askings.Add(askings.Count + 1);
                        return (askings.Count == 1 ? new[] { 1, 2 } : new[] { 2, 1 })
                            .ToAsyncEnumerable();
                    })
                )
                .ToListAsync()
        );
    }

    [Fact]
    public async Task BranchRecall_Projection_AnswersWithTheStagedChanges_ForADeterministicQuery()
    {
        var author = Guid.NewGuid();
        var branch = new RamMemory(new ExampleBlueprint())
            .Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );

        Assert.Equal(
            1,
            await branch.Projection(
                new PostCountQuery(author)
            )
        );
    }

    [Fact]
    public async Task Recall_Aggregate_AnswersAsBefore_ForAnAnswerThatShowsNoValues()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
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
                new AsAggregateQuery<AsBlob<Poster>>(recall => recall.All<AsBlob<Poster>>())
            )
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Recall_Projection_AsksTheFirstQueryOfAKindTwice()
    {
        var askings = new List<int>();

        await new RamMemory(new ExampleBlueprint())
            .Projection(
                new AsProjectionQuery<int>(async recall =>
                {
                    askings.Add(askings.Count + 1);
                    return await recall.All<Post>()
                        .CountAsync();
                })
            );

        Assert.Equal([1, 2], askings);
    }

    [Fact]
    public async Task BranchRecall_Projection_AsksTheFirstQueryOfAKindTwice()
    {
        var askings = new List<int>();

        await new RamMemory(new ExampleBlueprint())
            .Branches()
            .Branch()
            .Projection(
                new AsProjectionQuery<int>(async recall =>
                {
                    askings.Add(askings.Count + 1);
                    return await recall.All<Post>()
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

        await new RamMemory(new ExampleBlueprint())
            .Projection(
                new NestedAskingQuery(depth, askings)
            );

        Assert.Equal([1, 2], askings);
    }

    [Fact]
    public async Task Recall_Projection_AsksBothTimesOfTheSameEntities_WhenAnotherBranchCommitsBetweenTheAsks()
    {
        var author = Guid.NewGuid();
        var askings = new List<int>();
        var memory = new RamMemory(new ExampleBlueprint());
        var meddling = Task.CompletedTask;

        await memory.Projection(
            new AskReportingPostCountQuery(
                author,
                askings,
                async asked =>
                {
                    if (asked == 1)
                    {
                        // The commit belongs to another piece of work, which the turn of this query must not carry along.
                        using (ExecutionContext.SuppressFlow())
                            meddling = Task.Run(async () =>
                            {
                                var meddlingBranch = memory.Branches()
                                    .Branch();
                                await meddlingBranch.Save(
                                    new Post(Guid.NewGuid(), author, "meddling", 0, DateTime.UtcNow)
                                );
                                await meddlingBranch.Commit();
                            });
                        // A commit that could run now would be seen by the second ask.
                        await Task.WhenAny(
                            meddling,
                            Task.Delay(300)
                        );
                    }
                }
            )
        );
        await meddling;

        Assert.Equal([1, 2], askings);
    }

    [Fact]
    public async Task Recall_Projection_AsksTheSecondQueryOfAKindOnce()
    {
        var askings = new List<int>();
        var memory = new RamMemory(new ExampleBlueprint());
        await memory.Projection(
            CountingQuery(askings)
        );

        await memory.Projection(
            CountingQuery(askings)
        );

        Assert.Equal([1, 2, 3], askings);
    }

    [Fact]
    public async Task Recall_Projection_AsksEachKindTwice()
    {
        var askings = new List<int>();
        var memory = new RamMemory(new ExampleBlueprint());
        await memory.Projection(
            CountingQuery(askings)
        );

        await memory.Projection(
            new AskReportingPostCountQuery(Guid.NewGuid(), askings, _ => Task.CompletedTask)
        );

        Assert.Equal([1, 2, 3, 4], askings);
    }

    [Fact]
    public async Task Recall_Projection_Throws_EachTimeItIsAsked_WhenTheQueryAnswersDifferentlyTheSecondTime()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        await Record.ExceptionAsync(() =>
            memory.Projection(
                new TimesAskedQuery([])
            )
        );

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            memory.Projection(
                new TimesAskedQuery([])
            )
        );
    }

    private static AsProjectionQuery<int> CountingQuery(List<int> askings) =>
        new(async recall =>
        {
            askings.Add(askings.Count + 1);
            return await recall.All<Post>()
                .CountAsync();
        });
}
