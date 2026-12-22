using System.Linq.Expressions;
using Apia.Kinds;
using OneOf;

namespace Apia.Identity;

/// <summary>
/// Identities of one entity, whose id the given member holds: <c>new EntityIdentities&lt;Post&gt;(post =>
/// post.PostId)</c>.
/// </summary>
public sealed class EntityIdentities<TEntity>(Expression<Func<TEntity, Guid>> member) : IIdentities
{
    private readonly Lazy<EntityId<TEntity>> id = new(() =>
        CompiledId(
            OwnMember(member)
        )
    );

    public OneOf<EntityId<T>, None> Identity<T>()
    {
        var idKind = new ComparedOwnKind<EntityId<TEntity>>();
        return idKind.IsOwn<EntityId<T>>()
            ? idKind.Own<EntityId<T>>(id.Value)
            : new None(typeof(T));
    }

    /// <summary>The id that the member holds.</summary>
    private static EntityId<TEntity> CompiledId(Expression<Func<TEntity, Guid>> member) => new(member, member.Compile());

    /// <summary>The expression, where it reads a member of the entity itself.</summary>
    private static Expression<Func<TEntity, Guid>> OwnMember(Expression<Func<TEntity, Guid>> member) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        member.Body is MemberExpression { Expression: ParameterExpression }
#pragma warning restore STRICT1022
            ? member
            : throw new ArgumentException(
                $"The id of {typeof(TEntity).Name} is given by {member}, which reads no member of the entity itself. "
                + $"Name the member that holds the id, or implement IIdentity<{typeof(TEntity).Name}>.",
                nameof(member)
            );
}
