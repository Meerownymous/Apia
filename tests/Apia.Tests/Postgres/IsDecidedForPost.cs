using Apia.Postgres;
using Apia.Tests.Entities;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>Whether, with these Marten options, only the database can refuse a session that stores one post.</summary>
public sealed class IsDecidedForPost(Action<StoreOptions> configured)
    : FactEnvelope(() =>
    {
        var session = new ExampleDocumentStore("Host=localhost", "public", configured)
            .LightweightSession();
        session.Store(new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch));
        return new IsDecidedByDatabase(session)
            .Holds();
    });
