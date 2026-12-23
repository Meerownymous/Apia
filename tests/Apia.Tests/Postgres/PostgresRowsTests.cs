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
        var adaRows = new PostgresRows<Post>(
            documents,
            new AsCondition<Post>(post => post.AuthorId == ada)
        );
        var hisRows = new PostgresRows<Post>(
            documents,
            new AsCondition<Post>(post => post.Content == "his")
        );
        var adaSource = await adaRows.Source(command.Parameters);
        command.CommandText =
            $"select string_agg(a.data ->> 'Content' || ' ' || (h.data ->> 'Content'), ',') from {adaSource} a cross join {await hisRows.Source(command.Parameters)} h";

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
    public async Task Source_GivesTheRow_WhoseMemberArrayHoldsAWantedId()
    {
        var track = new Track(Guid.NewGuid(), "one");
        Guid[] wantedIds = [track.TrackId];
        await using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Album>()
                    .Identity(album => album.AlbumId)
        );
        await using var session = documents.LightweightSession();
        session.Store(
            new Album(Guid.NewGuid(), "wanted", [track], DayOfWeek.Friday),
            new Album(Guid.NewGuid(), "other", [new Track(Guid.NewGuid(), "two")], DayOfWeek.Friday)
        );
        await session.SaveChangesAsync();
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        var source = await new PostgresRows<Album>(
            documents,
            new AsCondition<Album>(album => album.Tracks.Any(held => wantedIds.Contains(held.TrackId)))
        ).Source(command.Parameters);
        command.CommandText = $"select string_agg(a.data ->> 'Title', ',') from {source} a";

        Assert.Equal("wanted", await command.ExecuteScalarAsync());
    }
}
