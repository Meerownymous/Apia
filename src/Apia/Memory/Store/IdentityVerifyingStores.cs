using System.Collections.Concurrent;
using Apia.Identity;

namespace Apia.Memory.Store;

/// <summary>
/// The given stores, whose reads and writes throw InvalidOperationException for an entity without an identity; a read
/// of the id of all zeroes passes.
/// </summary>
public sealed class IdentityVerifyingStores(IIdentities identities, IStores inner) : IStores
{
    // A store is kept for each entity, so that a read looks its identity up once.
    private readonly ConcurrentDictionary<Type, object> verifyingStores = new();

    public IStore<T> Store<T>() =>
        // The map keeps one object for each entity, and C# has no type that ties the key to the value.
#pragma warning disable STRICT1021
        (IStore<T>)verifyingStores.GetOrAdd(typeof(T), static (_, stores) => stores.VerifyingStore<T>(), this);
#pragma warning restore STRICT1021

    /// <summary>The store of one entity, verifying that it has an identity.</summary>
    private IStore<T> VerifyingStore<T>() =>
        new IdentityVerifyingStore<T>(
            new KnownIdentity<T>(identities),
            inner.Store<T>()
        );

    /// <summary>
    /// The given store, whose reads and writes throw InvalidOperationException for an entity without an identity; a
    /// read of the id of all zeroes passes.
    /// </summary>
    private sealed class IdentityVerifyingStore<T>(IIdentity<T> identity, IStore<T> inner)
        : StoreEnvelope<T>(
            id =>
                // An id of all zeroes identifies nothing, so its read stands for every entity, one without an identity too.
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
        /// <summary>The given store, where the identities know the entity.</summary>
        private static IStore<T> Verified(IIdentity<T> identity, IStore<T> inner)
        {
            identity.Statement();
            return inner;
        }
    }
}
