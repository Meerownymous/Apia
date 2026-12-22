using Apia.Postgres;
using Apia.Tests.Entities;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>Whether an upsert writes a post directly, under these Marten options.</summary>
public sealed class IsDirectForPost(Action<StoreOptions> configured)
    : FactEnvelope(() =>
        new IsUpsertedDirectly(
            // The session is never used, so no database is asked.
            new ExampleDocumentStore("Host=localhost", "public", configured)
                .LightweightSession()
                .DocumentStore
                .Options
                .FindOrResolveDocumentType(typeof(Post))
        ).Holds()
    );
