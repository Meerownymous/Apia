using System.Linq.Expressions;
using System.Reflection;
using Apia.Identity;
using Apia.Memory.Store;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>The given change staging stores, which note the id member of each kind of entity asked for.</summary>
public sealed class MemberNotingStagingStores(
    IIdentities identities, IDictionary<Type, MemberInfo> members, IChangeStagingStores<IDocumentSession> inner
)
    : IChangeStagingStores<IDocumentSession>
{
    public OneOf<IStore<T>, None> Store<T>(IDocumentSession session)
    {
        identities.Identity<T>()
            .Switch(Note, _ => { });
        return inner.Store<T>(session);
    }

    /// <summary>Notes the member that the identity names, if it names one.</summary>
    private void Note<T>(EntityId<T> id)
    {
        // Reading first avoids the lock that each write takes. Writing twice does no harm, for the member is the same.
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        if (id.Expression.Body is MemberExpression { Expression: ParameterExpression } named && !members.ContainsKey(typeof(T)))
#pragma warning restore STRICT1022
            members[typeof(T)] = named.Member;
    }
}
