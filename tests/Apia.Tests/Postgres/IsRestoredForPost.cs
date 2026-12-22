using Apia.Postgres;
using Apia.Tests.Entities;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>Whether one upsert restores a soft deleted post, under these further Marten options.</summary>
public sealed class IsRestoredForPost(Action<StoreOptions> configured)
    : FactEnvelope(() =>
    {
        // The session is never used, so no database is asked.
        var session = new ExampleDocumentStore(
            "Host=localhost",
            "public",
            options =>
            {
                options.Schema.For<Post>()
                    .SoftDeleted();
                configured(options);
            }
        ).LightweightSession();
        return new IsRestoredByUpsert(
            session,
            session.DocumentStore.Options.FindOrResolveDocumentType(typeof(Post))
        ).Holds();
    });
