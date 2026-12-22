using Apia.Memory.Entities;
using Apia.Postgres;
using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class PostgresRowsTests
{
    [SkippableFact]
    public async Task Source_KeepsTheValuesOfTwoConditionsApart_InOneStatement()
    {
        var ada = Guid.NewGuid();
        await using var documents = new ExampleDocumentStore(new PostgresServer());
        await using var session = documents.LightweightSession();
        session.Store(
            new Post(Guid.NewGuid(), ada, "hers", 0, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), Guid.NewGuid(), "his", 0, DateTime.UnixEpoch)
        );
        await session.SaveChangesAsync();
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        var byAda = new PostgresRows<Post>(
            documents,
            new AsCondition<Post>(post => post.AuthorId == ada)
        );
        var his = new PostgresRows<Post>(
            documents,
            new AsCondition<Post>(post => post.Content == "his")
        );
        command.CommandText =
            $"select string_agg(a.data ->> 'Content' || ' ' || (h.data ->> 'Content'), ',') "
            + $"from {await byAda.Source(command.Parameters)} a cross join {await his.Source(command.Parameters)} h";

        Assert.Equal("hers his", await command.ExecuteScalarAsync());
    }

    [SkippableFact]
    public async Task Source_Throws_WhereTheConditionLiesOutsideTheLanguage()
    {
        await using var documents = new ExampleDocumentStore(new PostgresServer());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new PostgresRows<Post>(
                documents,
                new AsCondition<Post>(post => post.Content.ToUpper() == "MINE")
            ).Source(new NpgsqlCommand().Parameters)
        );
    }

    [SkippableFact]
    public async Task Source_IsReadable_BeforeTheFirstEntityIsStored()
    {
        await using var documents = new ExampleDocumentStore(new PostgresServer());
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"select count(*)::int from {await new AllPostgresRows<Post>(documents).Source(command.Parameters)} p";

        Assert.Equal(0, await command.ExecuteScalarAsync());
    }
}
