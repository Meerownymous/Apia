using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>
/// Identities of the one type TEntity, whose id the given member holds: <c>new IdentitiesOfType&lt;Post&gt;(post =>
/// post.PostId)</c>.
/// </summary>
public sealed class IdentitiesOfType<TEntity>(Expression<Func<TEntity, Guid>> member) : IIdentities
{
    private readonly Lazy<Expression<Func<TEntity, Guid>>> id = new(() => OwnMember(member));

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() =>
        id.Value is Expression<Func<T, Guid>> stated
            ? stated
            : new None(typeof(T));

    /// <summary>The expression, where it reads a member of the entity itself.</summary>
    private static Expression<Func<TEntity, Guid>> OwnMember(Expression<Func<TEntity, Guid>> member) =>
        member.Body is MemberExpression { Expression: ParameterExpression }
            ? member
            : throw new ArgumentException(
                $"The id of {typeof(TEntity).Name} is given by {member}, which reads no member of the entity itself. "
                + $"Name the member that holds the id, or implement IIdentity<{typeof(TEntity).Name}>.",
                nameof(member)
            );
}
