using Apia.Identity;
using Apia.Kinds;
using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>The given stores, which note the revisions of the entities they read.</summary>
// An entity without an identity has no revision.
public sealed class RevisionNotingStores(IStores inner, IIdentities identities, IStagings stagings) : IStores
{
    // They are made for each branch, and a branch reads few kinds of entities.
    private readonly KeptKindValues notingStores = new();

    public IStore<T> Store<T>() =>
        notingStores.Value(
            (identities, inner, stagings),
            static parts =>
                parts.identities.Identity<Revision<T>>()
                    .Match<IStore<T>>(
                        _ =>
                            new RevisionNotingStore<T>(
                                parts.inner.Store<T>(),
                                parts.inner.Store<Revision<T>>(),
                                parts.stagings.Staging<Revision<T>>()
                            ),
                        _ => parts.inner.Store<T>()
                    )
        );
}
