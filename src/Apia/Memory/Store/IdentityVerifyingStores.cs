using Apia.Identity;
using Apia.Sources;

namespace Apia.Memory.Store;

/// <summary>Stores that throw InvalidOperationException for an entity without an identity.</summary>
// Reading an id of all zeroes doesn't need an identity.
public sealed class IdentityVerifyingStores(IIdentities identities, IStores inner) : IStores
{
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
    // Reading an id of all zeroes doesn't need an identity.
    private sealed class IdentityVerifyingStore<T>(IIdentity<T> identity, IStore<T> inner)
        : StoreEnvelope<T>(
            id =>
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
        private static IStore<T> Verified(IIdentity<T> identity, IStore<T> inner)
        {
            identity.Statement();
            return inner;
        }
    }
}
