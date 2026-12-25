using System.Linq.Expressions;
using System.Reflection;
using Apia.Memory.Blueprint;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Memory;
using Apia.Query;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// The given warps, which note the id member and indexed members of each kind of entity they ask for.
/// </summary>
public sealed class MemberNotingWarps(
    IBlueprint blueprint,
    IDictionary<Type, MemberInfo> idMembers,
    IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers,
    Lazy<IWarps> inner
)
    : IWarps
{
    // A warp does not read through the stores, so the members are noted here, before Marten maps the entity.
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
        inner.Value.Results(
            query,
            recall,
            new MemberNotingScopes(blueprint, idMembers, indexMembers, scopes)
        );

    // A warp does not read through the stores, so the members are noted here, before Marten maps the entity.
    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
        inner.Value.Result(
            query,
            recall,
            new MemberNotingScopes(blueprint, idMembers, indexMembers, scopes)
        );

    /// <summary>
    /// The given scopes, which note the id member and indexed members of each kind of entity asked for.
    /// </summary>
    private sealed class MemberNotingScopes(
        IBlueprint blueprint,
        IDictionary<Type, MemberInfo> idMembers,
        IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers,
        IScopes inner
    )
        : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>()
        {
            // Reading first avoids the lock that each write takes. Writing twice does no harm, for the members are the
            // same.
            if (!indexMembers.ContainsKey(typeof(T)))
                indexMembers[typeof(T)] = blueprint.Indexes()
                    .Of<T>()
                    .Select(index => index.Members)
                    .ToList();
            if (!idMembers.ContainsKey(typeof(T)))
                blueprint.Identities()
                    .Identity<T>()
                    .Switch(
                        id =>
                        {
                            // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
                            if (id.Expression.Body is MemberExpression { Expression: ParameterExpression } named)
#pragma warning restore STRICT1022
                                idMembers[typeof(T)] = named.Member;
                        },
                        _ => { }
                    );
            return inner.Scope<T>();
        }
    }
}
