using Apia.Postgres;
using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class AllPostgresRowsTests
{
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
            $"select string_agg(p.data ->> 'Content', ',') from {await new AllPostgresRows<Post>(documents).Source(command.Parameters)} p";

        Assert.Equal("kept", await command.ExecuteScalarAsync());
    }
}
