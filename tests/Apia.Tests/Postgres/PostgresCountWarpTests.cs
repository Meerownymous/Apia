using Apia.Memory.Blueprint;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Planting;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Storing;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class PostgresCountWarpTests
{
    [SkippableFact]
    public async Task Result_SendsNoReadOfEntities_InAMemoryOverAMartenStore()
    {
        var commands = new List<string>();
        var memory = new CommandMemory(new PostgresServer(), commands);
        await new PlantableEntities<Post>(new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch))
            .Plant(memory);
        commands.Clear();
        await memory.Recall()
            .Projection(new CountQuery<Post>());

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
        await new PlantableEntities<Post>(new Post(Guid.NewGuid(), author, "post", 0, DateTime.UnixEpoch))
            .Plant(memory);
        await new PostTimeDamage(connection, schema)
            .Happen();

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(new CountQuery<Post>(post => post.AuthorId == author))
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
        await new PlantableEntities<Post>(new Post(Guid.NewGuid(), author, "post", 0, DateTime.UnixEpoch))
            .Plant(memory);
        await new PostTimeDamage(connection, schema)
            .Happen();

        Assert.Equal(
            1,
            await memory.Scoped(new OwnerScopes<Post>(post => post.AuthorId, author))
                .Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableFact]
    public async Task Result_CountsInSql_WhereAFeatureHidesByACondition()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            connection,
            schema,
            new EntityBlueprint<Post>(post => post.PostId, new ValueHidingFeature("Content", "archived"))
        );
        await new PlantableEntities<Post>(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "archived", 0, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), Guid.NewGuid(), "shown", 0, DateTime.UnixEpoch)
        ).Plant(memory);
        await new PostTimeDamage(connection, schema)
            .Happen();

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableFact]
    public async Task Result_CountsInSql_WhereThePostsAreSeldomWritten()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            connection,
            schema,
            new EntityBlueprint<Post>(post => post.PostId)
                .SeldomWritten()
        );
        await new PlantableEntities<Post>(new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch))
            .Plant(memory);
        await new PostTimeDamage(connection, schema)
            .Happen();

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableFact]
    public async Task Result_CountsAnUnreadablePost_InABranch()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new IndexedPostMemory(connection, schema);
        await new PlantableEntities<Post>(new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch))
            .Plant(memory);
        await new PostTimeDamage(connection, schema)
            .Happen();

        Assert.Equal(
            1,
            await memory.NewBranch()
                .Recall()
                .Projection(new CountQuery<Post>())
        );
    }

    [SkippableFact]
    public async Task Result_CountsWhereTheBranchesCommit_InABranch()
    {
        var memory = new ExamplePostgresMemory(
            new ExampleDocumentStore(new PostgresServer()),
            new ExampleDocumentStore(new PostgresServer())
        );
        await new PlantableEntities<Post>(new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch))
            .Plant(memory);

        Assert.Equal(
            1,
            await memory.NewBranch()
                .Recall()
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
                new IdNotingIdentity<Post>(new PostIdentity(), [])
            )
        );

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            memory.Recall()
                .Projection(new CountQuery<Post>())
        );
    }
}
