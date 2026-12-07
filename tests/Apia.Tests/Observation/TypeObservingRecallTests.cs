using System.Collections.Concurrent;
using Apia.Composition;
using Apia.Memory;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Observation;

/// <summary>A recall that records every entity type opened through it, a query asked within included.</summary>
public sealed class TypeObservingRecallTests
{
    [Fact]
    public void Vault_RecordsTheTypeItOpens()
    {
        var opened = new ConcurrentBag<Type>();
        new TypeObservingRecall(
            new RamMemory(new ExampleIdentities(), new EmptyWarps())
                .Recall(),
            new EmptyWarps(),
            opened
        )
            .Vault<Post>();

        Assert.Equal(new[] { typeof(Post) }, opened);
    }

    [Fact]
    public async Task Vault_ReadsTheRecallItWraps()
    {
        var memory = new RamMemory(new ExampleIdentities(), new EmptyWarps());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Single(
            await new TypeObservingRecall(memory.Recall(), new EmptyWarps(), new ConcurrentBag<Type>())
                .Vault<Post>()
                .All()
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Aggregate_RecordsTheTypesItsQueryOpens()
    {
        var opened = new ConcurrentBag<Type>();
        await new TypeObservingRecall(
            new RamMemory(new ExampleIdentities(), new EmptyWarps())
                .Recall(),
            new EmptyWarps(),
            opened
        )
            .Aggregate(new AllPostsQuery())
            .ToListAsync();

        Assert.Equal(new[] { typeof(Post) }, opened);
    }

    [Fact]
    public async Task Projection_RecordsTheTypesOfTheQueryItsQueryAsks()
    {
        var opened = new ConcurrentBag<Type>();
        await new TypeObservingRecall(
            new RamMemory(new ExampleIdentities(), new EmptyWarps())
                .Recall(),
            new EmptyWarps(),
            opened
        )
            .Projection(new AskedMeasurementCountQuery());

        Assert.Contains(typeof(Measurement), opened);
    }

    [Fact]
    public async Task Projection_RecordsTheTypesTheWarpNames()
    {
        var opened = new ConcurrentBag<Type>();
        await new TypeObservingRecall(
            new RamMemory(new ExampleIdentities(), new EmptyWarps())
                .Recall(),
            new EmptyWarps()
                .With(
                    new HandWrittenPostCount(41)
                ),
            opened
        )
            .Projection(
                new PostCountQuery(Guid.NewGuid())
            );

        Assert.Equal(new[] { typeof(Post) }, opened);
    }

    [Fact]
    public async Task Projection_ComesFromTheWarp_WhenOneWasGiven() =>
        Assert.Equal(
            41,
            await new TypeObservingRecall(
                new RamMemory(new ExampleIdentities(), new EmptyWarps())
                    .Recall(),
                new EmptyWarps()
                    .With(
                        new HandWrittenPostCount(41)
                    ),
                new ConcurrentBag<Type>()
            )
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );

    [Fact]
    public async Task Aggregate_RecordsWhatTheWarpOpensThroughItsRecall()
    {
        var memory = new RamMemory(new ExampleIdentities(), new EmptyWarps());
        var author = new User(Guid.NewGuid(), "Ada");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(author);
        await branch.Commit();
        var opened = new ConcurrentBag<Type>();
        await new TypeObservingRecall(
            memory.Recall(),
            new EmptyWarps()
                .With(new ConditionedUserFeed()),
            opened
        )
            .Aggregate(
                new UserFeedQuery(author.UserId, 3)
            )
            .ToListAsync();

        Assert.Equal(
            new[] { typeof(Comment), typeof(Post), typeof(User) },
            opened.Distinct()
                .OrderBy(type => type.Name)
        );
    }
}
