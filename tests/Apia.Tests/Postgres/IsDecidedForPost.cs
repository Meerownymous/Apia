using Apia.Postgres;
using Apia.Tests.Entities;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>
/// The fact that only the database can refuse a session that stores one post, with these Marten options.
/// </summary>
public sealed class IsDecidedForPost(Action<StoreOptions> configured)
    : FactEnvelope(() =>
    {
        // The session stores nothing in a database here, so it needs no connection.
        var session = new ExampleDocumentStore("Host=localhost", "public", configured)
            .LightweightSession();
        session.Store(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch)
        );
        return new IsDecidedByDatabase(session)
            .Holds();
    });
