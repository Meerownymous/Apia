using System.Linq.Expressions;
using Apia.Identity;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>
/// The given stores, whose every read and write throws InvalidOperationException naming the entity where the given
/// identities know none for it; a read of the id of all zeroes passes.
/// </summary>
public sealed class IdentityVerifyingStores(IIdentities identities, IStores inner) : IStores
{
    public IStore<T> Store<T>() => new IdentityVerifyingStore<T>(identities, inner.Store<T>());

    /// <summary>
    /// The given store, whose every read and write throws InvalidOperationException naming the entity where the given
    /// identities know none for it; a read of the id of all zeroes passes.
    /// </summary>
    private sealed class IdentityVerifyingStore<T>(IIdentities identities, IStore<T> inner) : IStore<T>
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
            identities.KnownIdentity<T>();
            return inner;
        }
    }
}
