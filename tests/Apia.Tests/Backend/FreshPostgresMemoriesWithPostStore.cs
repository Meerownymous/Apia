using Apia.Composition;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten;

namespace Apia.Tests.Backend;

/// <summary>Memories in Postgres at the given connection, posts kept by a store of their own in the same session.</summary>
public sealed class FreshPostgresMemoriesWithPostStore(string connection) : FreshMemoriesEnvelope(
    new FreshPostgresMemories(
        connection,
        new EmptyTargetedStores<IDocumentSession>()
            .With(session => new PostgresStore<Post>(session, new PostIdentity()))
    )
);
