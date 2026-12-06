using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using JasperFx;
using Marten;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>How a Postgres store writes many entities and streams what it reads, on a real database.</summary>
public sealed class PostgresStoreTests
{
    [SkippableFact]
    public async Task Commit_OfAThousandPosts_UpsertsThemInOneStatement()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available");
        var executed = new List<string>();
        var memory = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.AutoCreateSchemaObjects = AutoCreate.All;
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<Post>().Identity(post => post.PostId);
                options.Logger(new RecordedStatements(executed));
            }),
            new ExampleIdentities(),
            new EmptyWarps(),
            new ProcessGuard(new SemaphoreSlim(4, 4)));
        var warming = memory.Branches().Branch();
        await warming.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "warming", 0, DateTime.UnixEpoch));
        await warming.Commit();
        var branch = memory.Branches().Branch();
        foreach (var index in Enumerable.Range(0, 1000))
            await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch));
        executed.Clear();
        await branch.Commit();

        Assert.Single(executed, statement => statement.Contains("mt_upsert_post"));
    }

    [SkippableFact]
    public async Task Commit_OfManyPosts_NamesTheirTypeAsMartenDoes()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available");
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.AutoCreateSchemaObjects = AutoCreate.All;
                options.DatabaseSchemaName = schema;
                options.Schema.For<Post>().Identity(post => post.PostId);
            }),
            new ExampleIdentities(),
            new EmptyWarps(),
            new ProcessGuard(new SemaphoreSlim(4, 4)));
        var branch = memory.Branches().Branch();
        foreach (var index in Enumerable.Range(0, 100))
            await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch));
        await branch.Commit();
        await using var database = new NpgsqlConnection(connection);
        await database.OpenAsync();
        await using var query = new NpgsqlCommand(
            $"select distinct mt_dotnet_type from {schema}.mt_doc_post", database);
        var named = new List<string>();
        await using var rows = await query.ExecuteReaderAsync();
        while (await rows.ReadAsync())
            named.Add(rows.GetString(0));

        Assert.Equal(new[] { typeof(Post).FullName }, named);
    }

    [SkippableFact]
    public async Task All_HandsOutItsFirstEntity_BeforeReadingTheLast()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available");
        var read = new List<Type>();
        var memory = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.AutoCreateSchemaObjects = AutoCreate.All;
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<Post>().Identity(post => post.PostId);
                options.Serializer(new RecordedSerializer(options.Serializer(), read));
            }),
            new ExampleIdentities(),
            new EmptyWarps(),
            new ProcessGuard(new SemaphoreSlim(4, 4)));
        var branch = memory.Branches().Branch();
        foreach (var index in Enumerable.Range(0, 200))
            await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch));
        await branch.Commit();
        read.Clear();
        await using var streamed = memory.Recall().Vault<Post>().All().GetAsyncEnumerator();
        await streamed.MoveNextAsync();

        Assert.Single(read);
    }

    [SkippableFact]
    public async Task Matching_HandsOutItsFirstEntity_BeforeReadingTheLast()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available");
        var read = new List<Type>();
        var memory = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.AutoCreateSchemaObjects = AutoCreate.All;
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<Post>().Identity(post => post.PostId);
                options.Serializer(new RecordedSerializer(options.Serializer(), read));
            }),
            new ExampleIdentities(),
            new EmptyWarps(),
            new ProcessGuard(new SemaphoreSlim(4, 4)));
        var branch = memory.Branches().Branch();
        foreach (var index in Enumerable.Range(0, 200))
            await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch));
        await branch.Commit();
        read.Clear();
        await using var streamed = memory.Recall().Vault<Post>()
            .Matching(post => post.LikeCount >= 0)
            .GetAsyncEnumerator();
        await streamed.MoveNextAsync();

        Assert.Single(read);
    }
}
