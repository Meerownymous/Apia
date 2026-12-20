using System.Linq.Expressions;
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

    public OneOf<EntityId<T>, None> Identity<T>() =>
        // The interface is open to any entity and this class is made for one, so the type alone links the two.
#pragma warning disable STRICT1022
        id is Lazy<EntityId<T>> ownId
            ? ownId.Value
            : new None(typeof(T));
#pragma warning restore STRICT1022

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
