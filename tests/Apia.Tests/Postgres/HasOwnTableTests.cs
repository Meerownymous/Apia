using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class HasOwnTableTests
{
    [SkippableFact]
    public void Holds_ForAnEntityWithAnId()
    {
        using var documents = new ExampleDocumentStore(new PostgresServer());

        Assert.True(
            new HasOwnTable<Post>(
                documents,
                new ExampleBlueprint()
                    .Identities(),
                new EmptyChangeStagingStores<IDocumentSession>()
            ).Holds()
        );
    }

    [SkippableFact]
    public void Fails_WithoutAnId()
    {
        using var documents = new ExampleDocumentStore(new PostgresServer());

        Assert.False(
            new HasOwnTable<Note>(
                documents,
                new ExampleBlueprint()
                    .Identities(),
                new EmptyChangeStagingStores<IDocumentSession>()
            ).Holds()
        );
    }

    [SkippableFact]
    public void Fails_WithAnAddedStore()
    {
        using var documents = new ExampleDocumentStore(new PostgresServer());

        Assert.False(
            new HasOwnTable<Post>(
                documents,
                new ExampleBlueprint()
                    .Identities(),
                new AsChangeStagingStores<IDocumentSession, Post>(session =>
                    new PostgresStore<Post>(session, new PostIdentity())
                )
            ).Holds()
        );
    }
}
