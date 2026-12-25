using Apia.Memory.Blueprint;
using Apia.Memory.Scope;
using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>Tests that a Postgres memory counts in its database, even without a warp from the caller.</summary>
public sealed class PostgresCountWarpTests
{
    [SkippableFact]
    public async Task Result_SendsNoReadOfEntities_InAMemoryOverAMartenStore()
    {
        var commands = new List<string>();
        var memory = new CommandMemory(new PostgresServer(), commands);
        await new Seeds<Post>(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch)
        ).Plant(memory);
        commands.Clear();
        await memory.Recall()
            .Projection(new CountQuery<Post>());

        // The count uses a connection of its own, so the sessions that note the commands do not see it.
        Assert.Empty(commands);
    }

    [SkippableFact]
    public async Task Result_CountsAnUnreadablePost_InAMemoryOfAConnectionString()
    {
        var author = Guid.NewGuid();
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new IndexedPostMemory(connection, schema);
        await new Seeds<Post>(
            new Post(Guid.NewGuid(), author, "post", 0, DateTime.UnixEpoch)
        ).Plant(memory);
        await new PostTimeDamage(connection, schema)
            .Happen();

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(
                    new CountQuery<Post>(post => post.AuthorId == author)
                )
        );
    }

    [SkippableFact]
    public async Task Result_CountsAnUnreadablePost_WithinAScope()
    {
        var author = Guid.NewGuid();
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new IndexedPostMemory(connection, schema);
        await new Seeds<Post>(
            new Post(Guid.NewGuid(), author, "post", 0, DateTime.UnixEpoch)
        ).Plant(memory);
        await new PostTimeDamage(connection, schema)
            .Happen();

        Assert.Equal(
            1,
            await memory.Scoped(
                new OwnerScopes<Post>(post => post.AuthorId, author)
            ).Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableFact]
    public async Task Result_Throws_WhereTheDocumentStoreNamesAnotherIdMember()
    {
        var memory = new ExamplePostgresMemory(
            new ExampleDocumentStore(
                new PostgresServer(),
                options =>
                    options.Schema.For<Post>()
                        .Identity(post => post.AuthorId)
            )
        );

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            memory.Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableFact]
    public async Task Result_Throws_WhereTheStoreOfTheBranchesAloneNamesAnotherIdMember()
    {
        var memory = new ExamplePostgresMemory(
            new ExampleDocumentStore(new PostgresServer()),
            new ExampleDocumentStore(
                new PostgresServer(),
                options =>
                    options.Schema.For<Post>()
                        .Identity(post => post.AuthorId)
            )
        );

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            memory.Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableFact]
    public async Task Result_Throws_WhereTheIdentityComputesTheId()
    {
        var memory = new PostgresMemory(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            new EntityBlueprint<Post>(
                // This identity notes each id, so it computes the id and names no member.
                new IdNotingIdentity<Post>(new PostIdentity(), [])
            )
        );

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            memory.Recall()
                .Projection(new CountQuery<Post>())
        );
    }
}
