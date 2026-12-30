using OneOf;

namespace Apia.Memory.Store;

/// <summary>Several change staging stores as one.</summary>
// The last one that has a store for the entity provides it.
public sealed class JoinedChangeStagingStores<TChangeSet>(params IChangeStagingStores<TChangeSet>[] given)
    : IChangeStagingStores<TChangeSet>
{
    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet)
    {
        OneOf<IStore<T>, None> answer = new None(typeof(T));
        for (var index = given.Length - 1; index >= 0 && answer.Match(static _ => false, static none => true); index--)
            answer = given[index].Store<T>(changeSet);
        return answer;
    }
}
