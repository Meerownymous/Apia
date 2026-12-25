using Apia.Kinds;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>The given change staging stores, answering for each entity again what they answered first.</summary>
public sealed class RememberingChangeStagingStores<TChangeSet>(IChangeStagingStores<TChangeSet> inner) : IChangeStagingStores<TChangeSet>
{
    private readonly KeptKindValues answers = new();

    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) =>
        answers.Value(
            (Stores: inner, ChangeSet: changeSet),
            static asked => asked.Stores.Store<T>(asked.ChangeSet)
        );
}
