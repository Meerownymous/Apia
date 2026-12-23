using Apia.Postgres;
using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class PostgresNumberTests
{
    [SkippableFact]
    public async Task Value_IsWhatTheStatementReads_WithItsParameters()
    {
        await using var documents = new ExampleDocumentStore(new PostgresServer());
        await using var session = documents.LightweightSession();
        session.Store(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "hers", 0, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), Guid.NewGuid(), "his", 0, DateTime.UnixEpoch)
        );
        await session.SaveChangesAsync();

        Assert.Equal(
            1,
            await new PostgresNumber(
                documents,
                new AllPostgresRows<Post>(documents),
                source => $"select count(*)::int from {source} p where p.data ->> 'Content' = @content",
                new NpgsqlParameter("content", "his")
            ).Value()
        );
    }

    [SkippableFact]
    public async Task Value_IsReadAnew_WhenAskedAgain()
    {
        await using var documents = new ExampleDocumentStore(new PostgresServer());
        var number = new PostgresNumber(
            documents,
            new AllPostgresRows<Post>(documents),
            source => $"select count(*)::int from {source} p where p.data ->> 'Content' = @content",
            new NpgsqlParameter("content", "his")
        );
        await number.Value();
        await using var session = documents.LightweightSession();
        session.Store(new Post(Guid.NewGuid(), Guid.NewGuid(), "his", 0, DateTime.UnixEpoch));
        await session.SaveChangesAsync();

        Assert.Equal(1, await number.Value());
    }

    [SkippableFact]
    public async Task Value_IsRead_WhereThePoolHoldsOneConnection()
    {
        await using var documents = new ExampleDocumentStore(
            $"{new PostgresServer().ConnectionString()};Maximum Pool Size=1;Timeout=3"
        );

        Assert.Equal(
            0,
            await new PostgresNumber(
                documents,
                new AllPostgresRows<Post>(documents),
                source => $"select count(*)::int from {source} p"
            ).Value()
        );
    }
}
