using System.Linq.Expressions;
using Apia.Kinds;
using OneOf;

namespace Apia.Identity;

/// <summary>
/// Identities of one entity, whose id the given member holds: <c>new EntityIdentities&lt;Post&gt;(post =>
/// post.PostId)</c>.
/// </summary>
public sealed class EntityIdentities<TEntity>(Func<EntityId<TEntity>> id) : IIdentities
{
    private readonly PresetKindValues<Lazy<EntityId<TEntity>>> ids = new(new Lazy<EntityId<TEntity>>(id));

    /// <summary>Identities of one entity, whose id the member holds.</summary>
    public EntityIdentities(Expression<Func<TEntity, Guid>> member)
        : this(() =>
            CompiledId(
                OwnMember(member)
            )
        )
    {
    }

    /// <summary>Identities of one entity, whose id the given identity derives.</summary>
    public EntityIdentities(IIdentity<TEntity> identity)
        : this(() => new EntityId<TEntity>(identity.Statement(), identity.Of))
    {
    }

    public OneOf<EntityId<T>, None> Identity<T>() =>
        ids.KeptValue<Lazy<EntityId<T>>>()
            .Match<OneOf<EntityId<T>, None>>(id => id.Value, _ => new None(typeof(T)));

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
