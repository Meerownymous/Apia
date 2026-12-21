using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Kinds;
using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>
/// The given stores, noting every revision of the entities they read; an entity without an identity has no revision.
/// </summary>
public sealed class RevisionNotingStores(IStores inner, IIdentities identities, IStagings stagings) : IStores
{
    // Made for each branch, and a branch reads few kinds of entities.
    private readonly KeptKindValues notingStores = new(
        new ConcurrentDictionary<Type, object>(1, 2)
    );

    public IStore<T> Store<T>() =>
        notingStores.Value(this, static stores => stores.NotingStore<T>());

    private IStore<T> NotingStore<T>() =>
        identities.Identity<Revision<T>>()
            .Match<IStore<T>>(
                _ =>
                    new RevisionNotingStore<T>(
                        inner.Store<T>(),
                        inner.Store<Revision<T>>(),
                        stagings.Staging<Revision<T>>()
                    ),
                _ => inner.Store<T>()
            );
}
