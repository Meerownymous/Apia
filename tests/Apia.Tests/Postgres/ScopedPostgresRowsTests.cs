using Apia.Memory.Scope;
using Apia.Postgres;
using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class ScopedPostgresRowsTests
{
    [SkippableFact]
    public async Task Source_GivesTheRowsWithinTheScope_WhereItNarrows()
    {
        var ada = Guid.NewGuid();
        await using var documents = new ExampleDocumentStore(new PostgresServer());
        await using var session = documents.LightweightSession();
        session.Store(
            new Post(Guid.NewGuid(), ada, "hers", 0, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), Guid.NewGuid(), "his", 0, DateTime.UnixEpoch)
        );
        await session.SaveChangesAsync();

        Assert.Equal(
            1,
            await new PostgresNumber(
                documents,
                new ScopedPostgresRows<Post>(
                    documents,
                    new OwnerScopes<Post>(post => post.AuthorId, ada)
                ),
                posts => $"select count(*)::int from {posts} p"
            ).Value()
        );
    }

    [SkippableFact]
    public async Task Source_GivesEveryRow_WhereNoScopeCoversTheEntity()
    {
        await using var documents = new ExampleDocumentStore(new PostgresServer());
        await using var session = documents.LightweightSession();
        session.Store(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "hers", 0, DateTime.UnixEpoch),
            new Post(Guid.NewGuid(), Guid.NewGuid(), "his", 0, DateTime.UnixEpoch)
        );
        await session.SaveChangesAsync();

        Assert.Equal(
            2,
            await new PostgresNumber(
                documents,
                new ScopedPostgresRows<Post>(
                    documents,
                    new EmptyScopes()
                ),
                posts => $"select count(*)::int from {posts} p"
            ).Value()
        );
    }

    [SkippableFact]
    public async Task Source_GivesNoRow_WhereTheScopeIncludesNone()
    {
        await using var documents = new ExampleDocumentStore(new PostgresServer());
        await using var session = documents.LightweightSession();
        session.Store(new Post(Guid.NewGuid(), Guid.NewGuid(), "hers", 0, DateTime.UnixEpoch));
        await session.SaveChangesAsync();

        Assert.Equal(
            0,
            await new PostgresNumber(
                documents,
                new ScopedPostgresRows<Post>(
                    documents,
                    new EntityScopes<Post>(
                        new ForbiddingScope<Post>()
                    )
                ),
                posts => $"select count(*)::int from {posts} p"
            ).Value()
        );
    }
}
