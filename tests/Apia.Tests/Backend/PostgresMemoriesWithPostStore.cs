using Apia.Composition;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten;

namespace Apia.Tests.Backend;

/// <summary>
/// The Postgres backend at the given connection, its posts kept by a store of their own, made in every session the
/// memory opens; a row of its own so a failure names the composition.
/// </summary>
public sealed class PostgresMemoriesWithPostStore(string connection) : TheoryMemoriesEnvelope(
    new PostgresMemories(
        connection,
        new EmptyStores<IDocumentSession>()
            .With(session => new PostgresStore<Post>(session, new PostIdentity()))
    )
);
