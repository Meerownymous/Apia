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
/// The given warps, noting, ahead of each answer, the id member and the members of each index of every entity the warp
/// asks for in its bypasses, as the blueprint names them.
/// </summary>
public sealed class MemberNotingWarps(
    IBlueprint blueprint,
    IDictionary<Type, MemberInfo> idMembers,
    IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers,
    Lazy<IWarps> inner
)
    : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition)
    {
        // A warp reads past the stores, so its entities take their members before Marten maps them.
        _ = inner.Value.Bypasses(
            query,
            new MemberNotingScopes(blueprint, idMembers, indexMembers)
        );
        return inner.Value.Results(query, recall, condition);
    }

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall)
    {
        // A warp reads past the stores, so its entities take their members before Marten maps them.
        _ = inner.Value.Bypasses(
            query,
            new MemberNotingScopes(blueprint, idMembers, indexMembers)
        );
        return inner.Value.Result(query, recall);
    }

    public bool Bypasses<T>(IAggregateQuery<T> query, IScopes scopes) => inner.Value.Bypasses(query, scopes);

    public bool Bypasses<T>(IProjectionQuery<T> query, IScopes scopes) => inner.Value.Bypasses(query, scopes);

    /// <summary>
    /// Scopes covering no entity, noting the id member and the members of each index of every entity asked for, as the
    /// blueprint names them.
    /// </summary>
    private sealed class MemberNotingScopes(
        IBlueprint blueprint,
        IDictionary<Type, MemberInfo> idMembers,
        IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers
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
                            if (id.Expression.Body is MemberExpression { Expression: ParameterExpression } named)
                                idMembers[typeof(T)] = named.Member;
                        },
                        _ => { }
                    );
            return new None();
        }
    }
}
