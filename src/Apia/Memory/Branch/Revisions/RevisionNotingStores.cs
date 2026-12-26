using Apia.Identity;
using Apia.Sources;
using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>Stores that note the revisions of the entities they read.</summary>
// An entity without an identity has no revision.
public sealed class RevisionNotingStores(IStores inner, IIdentities identities, IStagings stagings) : IStores
{
    // They are made for each branch, and a branch reads few kinds of entities.
    private readonly StickyObjectSource notingStores = new();

    public IStore<T> Store<T>() =>
        notingStores.Object(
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
