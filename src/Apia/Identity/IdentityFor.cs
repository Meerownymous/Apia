using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>
/// The identity of entities of type T, whose id the given member holds: <c>new IdentityFor&lt;Post&gt;(post =>
/// post.PostId)</c>.
/// </summary>
public sealed class IdentityFor<TEntity>(Expression<Func<TEntity, Guid>> member) : IIdentities
{
    private readonly Expression<Func<TEntity, Guid>> own = OwnMember(member);

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>()
        => own is Expression<Func<T, Guid>> stated
            ? OneOf<Expression<Func<T, Guid>>, None>.FromT0(stated)
            : new None();

    /// <summary>The expression, where it reads a member of the entity itself, which every backend can follow.</summary>
    private static Expression<Func<TEntity, Guid>> OwnMember(Expression<Func<TEntity, Guid>> member)
        => member.Body is MemberExpression { Expression: ParameterExpression }
            ? member
            : throw new ArgumentException(
                $"The id of {typeof(TEntity).Name} is given by {member}, which reads no member of the entity itself. "
                + $"Name the member that holds the id, or implement IIdentity<{typeof(TEntity).Name}>.",
                nameof(member)
            );
}
