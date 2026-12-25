using Apia.Memory;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>Tests of the memory that a blueprint makes: what it keeps, and what answers its queries.</summary>
public sealed class ImprintedMemoryTests
{
    [Fact]
    public async Task Recall_AnswersThroughTheWarps_AroundTheFeaturesOfTheBlueprints()
    {
        var answer = new Post(Guid.NewGuid(), Guid.NewGuid(), "from the backend", 0, DateTime.UtcNow);

        Assert.Equal(
            [answer],
            await new ImprintedMemory(
                new EmptyWarps()
                    .With(
                        new GivenAllPostsWarp(answer)
                    ),
                new RamContents(),
                (_, _) =>
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    ),
                new EntityBlueprint<Poster>(
                    poster => poster.PosterId,
                    new BlobFeature()
                )
            ).Aggregate(new AllPostsQuery())
                .ToListAsync()
        );
    }

    [Fact]
    public void Recall_StatesTheIdentitiesOfEveryBlueprint()
    {
        var statedIdentities = new List<IIdentities>();
        new ImprintedMemory(
            new EmptyWarps(),
            new RamContents(),
            (identities, _) =>
            {
                statedIdentities.Add(identities);
                return new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                );
            },
            new EntityBlueprint<User>(user => user.UserId),
            new EntityBlueprint<Post>(post => post.PostId)
        ).Recall();

        Assert.True(
            statedIdentities.Single()
                .Identity<User>()
                .Match(entityId => true, _ => false)
                    && statedIdentities.Single()
                        .Identity<Post>()
                        .Match(entityId => true, _ => false)
        );
    }

    [Fact]
    public void Recall_StatesTheIndexesOfEveryBlueprint()
    {
        var statedIndexes = new List<IIndexes>();
        new ImprintedMemory(
            new EmptyWarps(),
            new RamContents(),
            (_, indexes) =>
            {
                statedIndexes.Add(indexes);
                return new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                );
            },
            new EntityBlueprint<User>(
                user => user.UserId,
                new EntityIndexes<User>(user => user.Username)
            ),
            new EntityBlueprint<Post>(
                post => post.PostId,
                new EntityIndexes<Post>(post => new { post.AuthorId, post.CreatedAt })
            )
        ).Recall();

        Assert.Equal(
            ["Username", "AuthorId", "CreatedAt"],
            statedIndexes.Single()
                .Of<User>()
                .SelectMany(index => index.Members)
                .Concat(
                    statedIndexes.Single()
                        .Of<Post>()
                        .SelectMany(index => index.Members)
                ).Select(member => member.Name)
        );
    }

    [Fact]
    public void MakesAMemoryOfItsIdentitiesOnce()
    {
        var statedIdentities = new List<IIdentities>();
        var memory = new ImprintedMemory(
            new EmptyWarps(),
            new RamContents(),
            (identities, _) =>
            {
                statedIdentities.Add(identities);
                return new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                );
            },
            new EntityBlueprint<User>(user => user.UserId)
        );
        memory.Recall();
        memory.Memorizing();

        Assert.Single(statedIdentities);
    }

    [Fact]
    public void MakesNoMemoryOfItsIdentities_BeforeItIsAsked()
    {
        var statedIdentities = new List<IIdentities>();
        var _ = new ImprintedMemory(
            new EmptyWarps(),
            new RamContents(),
            (identities, _) =>
            {
                statedIdentities.Add(identities);
                return new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                );
            },
            new EntityBlueprint<User>(user => user.UserId)
        );

        Assert.Empty(statedIdentities);
    }
}
