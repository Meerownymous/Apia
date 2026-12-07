using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>The id an entity of type T keeps in one of its own members, such as <c>post => post.PostId</c>.</summary>
public sealed class MemberIdentity<T>(Expression<Func<T, Guid>> member) : IIdentity<T>
{
    private readonly Func<T, Guid> read = OwnMember(member).Compile();

    public Guid Of(T entity) => read(entity);

    /// <summary>The expression, where it reads a member of the entity itself, which every backend can follow.</summary>
    private static Expression<Func<T, Guid>> OwnMember(Expression<Func<T, Guid>> member)
        => member.Body is MemberExpression { Expression: ParameterExpression }
            ? member
            : throw new ArgumentException(
                $"The id of {typeof(T).Name} is given by {member}, which reads no member of the entity itself. "
                + $"Name the member that holds the id, or implement IIdentity<{typeof(T).Name}>.",
                nameof(member)
            );
}
