using Apia.Postgres;
using Apia.Tests.Entities;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>Whether the database alone decides a session that stores one post, under these Marten options.</summary>
public sealed class IsDecidedForPost(Action<StoreOptions> configured)
    : FactEnvelope(() =>
    {
        // The session stores without a connection, so no database is asked.
        var session = new ExampleDocumentStore("Host=localhost", "public", configured)
            .LightweightSession();
        session.Store(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch)
        );
        return new IsDecidedByDatabase(session)
            .Holds();
    });
