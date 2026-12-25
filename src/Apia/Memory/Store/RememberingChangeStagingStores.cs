using Apia.Kinds;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>The given change staging stores, which remember their first answer for each entity.</summary>
public sealed class RememberingChangeStagingStores<TChangeSet>(IChangeStagingStores<TChangeSet> inner) : IChangeStagingStores<TChangeSet>
{
    private readonly KeptKindValues answers = new();

    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) =>
        answers.Value(
            (Stores: inner, ChangeSet: changeSet),
            static asked => asked.Stores.Store<T>(asked.ChangeSet)
        );
}
