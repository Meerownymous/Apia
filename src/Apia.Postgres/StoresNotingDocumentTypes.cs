using Apia;
using Apia.Memory.Store;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>The given specialised stores, noting every type they leave to a Marten document table.</summary>
public sealed class StoresNotingDocumentTypes(IStoresIn<IDocumentSession> inner, ICollection<Type> documents)
    : IStoresIn<IDocumentSession>
{
    public OneOf<IStore<T>, None> Store<T>(IDocumentSession session)
        => inner.Store<T>(session).Match<OneOf<IStore<T>, None>>(
            specialised => OneOf<IStore<T>, None>.FromT0(specialised),
            none =>
            {
                documents.Add(typeof(T));
                return none;
            }
        );
}
