using Apia.Memory.Blobs;
using Apia.Postgres;
using Apia.Test.Shared.Databases;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class PostgresContentsTests
{
    [SkippableFact]
    public async Task Stream_WaitsForAConnection_BehindTwentyOpenStreams()
    {
        var location = Guid.NewGuid();
        var contents = new PostgresContents(
            $"{new PostgresServer().ConnectionString()};Timeout=5;Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}"
        );
        await contents.Write(
            location,
            new MemoryStream(new byte[1024 * 1024])
        );
        var streams = await Task.WhenAll(
            Enumerable.Range(0, 20)
                .Select(_ => contents.Stream(location))
        );
        var refusal = await Record.ExceptionAsync(() => contents.Stream(location));
        foreach (var stream in streams)
            await stream.DisposeAsync();

        Assert.IsType<NpgsqlException>(refusal);
    }

    [SkippableTheory]
    [InlineData("", 2)]
    [InlineData("Maximum Pool Size=2;", 1)]
    public async Task Stream_WaitsForAConnection_BehindAsManyAsThePoolCarries(string poolSetting, int poolSize)
    {
        var location = Guid.NewGuid();
        var contents = new PostgresContents(
            $"{new PostgresServer().ConnectionString()};{poolSetting}Timeout=5;"
            + "Connection Idle Lifetime=1;Connection Pruning Interval=1",
            $"apia_{Guid.NewGuid():N}",
            poolSize
        );
        await contents.Write(
            location,
            new MemoryStream(new byte[1024 * 1024])
        );
        var streams = await Task.WhenAll(
            Enumerable.Range(0, 2)
                .Select(_ => contents.Stream(location))
        );
        var refusal = await Record.ExceptionAsync(() => contents.Stream(location));
        foreach (var stream in streams)
            await stream.DisposeAsync();

        Assert.IsType<NpgsqlException>(refusal);
    }

    [SkippableFact]
    public async Task Remove_LeavesNoRows_OfAPartThatArrivesMeanwhile()
    {
        var location = Guid.NewGuid();
        var schema = $"apia_{Guid.NewGuid():N}";
        var connectionString = new PostgresServer()
            .ConnectionString();
        var contents = new PostgresContents(connectionString, schema);
        await contents.Upload(location, new AwaitedSize(3, 5_500_000))
            .Begin();
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var arriving = await connection.BeginTransactionAsync();
        await new NpgsqlCommand(
            $"select from {schema}.apia_uploads where id = '{location}' for update; "
            + $"insert into {schema}.apia_contents (id, part, data) values ('{location}', 0, 'abc')",
            connection
        ).ExecuteNonQueryAsync();
        var removal = contents.Remove([location]);
        await Task.Delay(500);
        await arriving.CommitAsync();
        await removal;

        Assert.Equal(
            0L,
            await new NpgsqlCommand($"select count(*) from {schema}.apia_contents", connection)
                .ExecuteScalarAsync()
        );
    }
}
