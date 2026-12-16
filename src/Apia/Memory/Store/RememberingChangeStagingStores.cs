using System.Collections.Concurrent;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>The given change staging stores, answering for each entity again what they answered first.</summary>
public sealed class RememberingChangeStagingStores<TChangeSet>(IChangeStagingStores<TChangeSet> inner) : IChangeStagingStores<TChangeSet>
{
    private readonly ConcurrentDictionary<Type, object> answers = new();

    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) =>
        (OneOf<IStore<T>, None>)answers.GetOrAdd(
            typeof(T),
            static (_, asked) => asked.Stores.Store<T>(asked.ChangeSet),
            (Stores: inner, ChangeSet: changeSet)
        );
}
