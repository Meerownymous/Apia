using Apia.Identity;
using Apia.Memory.Store;
using Marten;

namespace Apia.Postgres;

/// <summary>Whether the entity has an id and no added store keeps it.</summary>
public sealed class HasOwnTable<T>(
    IDocumentStore documents,
    IIdentities identities,
    IChangeStagingStores<IDocumentSession> changeStagingStores
) : FactEnvelope(() =>
{
    using var session = documents.LightweightSession();
    return identities.Identity<T>()
        .Match(identity => true, _ => false)
            && changeStagingStores.Store<T>(session)
                .Match(_ => false, none => true);
});
