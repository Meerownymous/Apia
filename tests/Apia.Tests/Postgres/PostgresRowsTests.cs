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
        var hisRows = new PostgresRows<Post>(
            documents,
            new AsCondition<Post>(post => post.Content == "his")
        );
        var adaSource = await new PostgresRows<Post>(
            documents,
            new AsCondition<Post>(post => post.AuthorId == ada)
        ).Source(command.Parameters);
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

    [SkippableFact]
    public async Task Source_GivesNoRow_BeforeTheFirstEntityIsStored()
    {
        await using var documents = new ExampleDocumentStore(new PostgresServer());
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"select count(*)::int from {await new PostgresRows<Post>(documents).Source(command.Parameters)} p";

        Assert.Equal(0, await command.ExecuteScalarAsync());
    }

    [SkippableFact]
    public async Task Source_LeavesOutSoftDeletedRowsAndOtherTenants()
    {
        var removed = new Post(Guid.NewGuid(), Guid.NewGuid(), "removed", 0, DateTime.UnixEpoch);
        await using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
                    .MultiTenanted()
        );
        await using var session = documents.LightweightSession();
        session.Store(removed, removed with { PostId = Guid.NewGuid(), Content = "kept" });
        session.ForTenant("another")
            .Store(removed with { PostId = Guid.NewGuid(), Content = "theirs" });
        await session.SaveChangesAsync();
        session.Delete<Post>(removed.PostId);
        await session.SaveChangesAsync();
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"select string_agg(p.data ->> 'Content', ',') from {await new PostgresRows<Post>(documents).Source(command.Parameters)} p";

        Assert.Equal("kept", await command.ExecuteScalarAsync());
    }

    [SkippableFact]
    public async Task Source_GivesTheRow_WhoseMissingValueDiffersFromTheWantedOne()
    {
        var me = Guid.NewGuid();
        await using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Booking>()
                    .Identity(booking => booking.BookingId)
        );
        await using var session = documents.LightweightSession();
        session.Store(
            new Booking(Guid.NewGuid()) { Remark = "kept" },
            new Booking(Guid.NewGuid()) { Remark = "cancelled", CancelledBy = me }
        );
        await session.SaveChangesAsync();
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        var source = await new PostgresRows<Booking>(
            documents,
            new AsCondition<Booking>(booking => booking.CancelledBy != me)
        ).Source(command.Parameters);
        command.CommandText = $"select string_agg(b.data ->> 'Remark', ',') from {source} b";

        Assert.Equal("kept", await command.ExecuteScalarAsync());
    }
}
