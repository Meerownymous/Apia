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
                .Select(_ => contents.RawData(location))
        );
        var refusal = await Record.ExceptionAsync(() => contents.RawData(location));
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
                .Select(_ => contents.RawData(location))
        );
        var refusal = await Record.ExceptionAsync(() => contents.RawData(location));
        foreach (var stream in streams)
            await stream.DisposeAsync();

        Assert.IsType<NpgsqlException>(refusal);
    }
}
