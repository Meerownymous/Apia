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

/// <summary>A recall that notes every entity type opened through it, a query asked within included.</summary>
public sealed class TypeNotingRecallTests
{
    [Fact]
    public void Entities_NotesTheTypeItOpens()
    {
        var opened = new ConcurrentBag<Type>();
        new TypeNotingRecall(
            new RamMemory(new ExampleBlueprints())
                .Recall(),
            new EmptyWarps(),
            opened
        )
            .Entities<Post>();

        Assert.Equal(new[] { typeof(Post) }, opened);
    }

    [Fact]
    public async Task Entities_ReadsTheRecallItWraps()
    {
        var memory = new RamMemory(new ExampleBlueprints());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "stored", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Single(
            await new TypeNotingRecall(memory.Recall(), new EmptyWarps(), new ConcurrentBag<Type>())
                .All<Post>()
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Aggregate_NotesTheTypesItsQueryOpens()
    {
        var opened = new ConcurrentBag<Type>();
        await new TypeNotingRecall(
            new RamMemory(new ExampleBlueprints())
                .Recall(),
            new EmptyWarps(),
            opened
        )
            .Aggregate(new AllPostsQuery())
            .ToListAsync();

        Assert.Equal(new[] { typeof(Post) }, opened);
    }

    [Fact]
    public async Task Projection_NotesTheTypesOfTheQueryItsQueryAsks()
    {
        var opened = new ConcurrentBag<Type>();
        await new TypeNotingRecall(
            new RamMemory(new ExampleBlueprints())
                .Recall(),
            new EmptyWarps(),
            opened
        )
            .Projection(new PostAndMeasurementCountQuery());

        Assert.Contains(typeof(Measurement), opened);
    }

    [Fact]
    public async Task Projection_NotesTheTypesTheWarpNames()
    {
        var opened = new ConcurrentBag<Type>();
        await new TypeNotingRecall(
            new RamMemory(new ExampleBlueprints())
                .Recall(),
            new EmptyWarps()
                .With(
                    new GivenPostCountWarp(41)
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
            await new TypeNotingRecall(
                new RamMemory(new ExampleBlueprints())
                    .Recall(),
                new EmptyWarps()
                    .With(
                        new GivenPostCountWarp(41)
                    ),
                new ConcurrentBag<Type>()
            )
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );

    [Fact]
    public async Task Aggregate_NotesWhatTheWarpOpensThroughItsRecall()
    {
        var memory = new RamMemory(new ExampleBlueprints());
        var author = new User(Guid.NewGuid(), "Ada");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(author);
        await branch.Commit();
        var opened = new ConcurrentBag<Type>();
        await new TypeNotingRecall(
            memory.Recall(),
            new EmptyWarps()
                .With(new ConditionedUserFeedWarp()),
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
