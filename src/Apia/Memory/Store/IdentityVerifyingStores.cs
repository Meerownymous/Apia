using System.Collections.Concurrent;
using System.Linq.Expressions;
using Apia.Identity;
using OneOf;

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
        (IStore<T>)verifyingStores.GetOrAdd(typeof(T), static (_, stores) => stores.VerifyingStore<T>(), this);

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
    private sealed class IdentityVerifyingStore<T>(IIdentity<T> identity, IStore<T> inner) : IStore<T>
    {
        public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id) =>
            // An id of all zeroes identifies nothing, so its read stands for every entity, one without an identity too.
            id == Guid.Empty
                ? inner.Entity(id)
                : Verified()
                    .Entity(id);

        public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) =>
            Verified()
                .Versions(ids);

        public IAsyncEnumerable<T> All() =>
            Verified()
                .All();

        public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
            Verified()
                .Matching(conditions);

        public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
            Verified()
                .Write(saved, removed, reads);

        /// <summary>The given store, where the identities know the entity.</summary>
        private IStore<T> Verified()
        {
            identity.Statement();
            return inner;
        }
    }
}
