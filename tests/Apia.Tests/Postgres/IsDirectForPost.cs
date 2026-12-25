using Apia.Postgres;
using Apia.Tests.Entities;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>The fact that a post is upserted directly, with these Marten options.</summary>
public sealed class IsDirectForPost(Action<StoreOptions> configured)
    : FactEnvelope(() =>
        new IsUpsertedDirectly(
            // The session is never used, so it needs no database.
            new ExampleDocumentStore("Host=localhost", "public", configured)
                .LightweightSession()
                .DocumentStore
                .Options
                .FindOrResolveDocumentType(typeof(Post))
        ).Holds()
    );
