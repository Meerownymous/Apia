using Apia.Sources;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>Change staging stores that remember their first answer for each entity.</summary>
public sealed class RememberingChangeStagingStores<TChangeSet>(IChangeStagingStores<TChangeSet> inner) : IChangeStagingStores<TChangeSet>
{
    private readonly StickyObjectSource answers = new();

    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) =>
        answers.Object(
            (Stores: inner, ChangeSet: changeSet),
            static asked => asked.Stores.Store<T>(asked.ChangeSet)
        );
}
