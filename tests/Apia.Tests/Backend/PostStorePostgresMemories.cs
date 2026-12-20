using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten;

namespace Apia.Tests.Backend;

/// <summary>Memories in Postgres on the given server, posts kept by a store of their own in the same session.</summary>
public sealed class PostStorePostgresMemories(IServer server) : FreshMemoriesEnvelope(
    new FreshPostgresMemories(
        server,
        new EmptyChangeStagingStores<IDocumentSession>()
            .With(session => new PostgresStore<Post>(session, new PostIdentity()))
    )
);
