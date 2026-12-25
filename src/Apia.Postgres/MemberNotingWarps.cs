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
/// The given warps, noting the id member and the index members of every entity a warp asks its scopes for.
/// </summary>
public sealed class MemberNotingWarps(
    IBlueprint blueprint,
    IDictionary<Type, MemberInfo> idMembers,
    IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers,
    Lazy<IWarps> inner
)
    : IWarps
{
    // A warp reads past the stores, so its entities take their members before Marten maps them.
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
        inner.Value.Results(
            query,
            recall,
            new MemberNotingScopes(blueprint, idMembers, indexMembers, scopes)
        );

    // A warp reads past the stores, so its entities take their members before Marten maps them.
    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
        inner.Value.Result(
            query,
            recall,
            new MemberNotingScopes(blueprint, idMembers, indexMembers, scopes)
        );

    /// <summary>The given scopes, noting the id member and the index members of every entity asked for.</summary>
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
            // Looking first spares every later answer the lock a write takes; writing twice writes the same members.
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
