using Apia.Identity;
using Apia.Sources;

namespace Apia.Memory.Store;

/// <summary>Stores that throw InvalidOperationException for an entity without an identity.</summary>
// A read of an id of all zeroes needs no identity.
public sealed class IdentityVerifyingStores(IIdentities identities, IStores inner) : IStores
{
    // A store is kept for each entity, so its identity is looked up once.
    private readonly StickyObjectSource verifyingStores = new();

    public IStore<T> Store<T>() =>
        verifyingStores.Object(
            (identities, inner),
            static parts =>
                new IdentityVerifyingStore<T>(
                    new KnownIdentity<T>(parts.identities),
                    parts.inner.Store<T>()
                )
        );

    /// <summary>Store that throws InvalidOperationException if its entity has no identity.</summary>
    // A read of an id of all zeroes needs no identity.
    private sealed class IdentityVerifyingStore<T>(IIdentity<T> identity, IStore<T> inner)
        : StoreEnvelope<T>(
            id =>
                // An id of all zeroes belongs to no entity, so its read needs no identity.
                (id == Guid.Empty ? inner : Verified(identity, inner))
                    .Entity(id),
            ids =>
                Verified(identity, inner)
                    .Versions(ids),
            () =>
                Verified(identity, inner)
                    .All(),
            conditions =>
                Verified(identity, inner)
                    .Matching(conditions),
            (saved, removed, reads) =>
                Verified(identity, inner)
                    .Write(saved, removed, reads)
        )
    {
        /// <summary>Store, refused if its entity has no identity.</summary>
        private static IStore<T> Verified(IIdentity<T> identity, IStore<T> inner)
        {
            identity.Statement();
            return inner;
        }
    }
}
