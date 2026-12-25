using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>The rule that gives an entity its id.</summary>
public interface IIdentity<T>
{
    /// <summary>The id of the given entity, which never changes and is never all zeroes.</summary>
    Guid Of(T entity);

    /// <summary>The id as an expression over the entity, such as <c>post => post.PostId</c>.</summary>
    Expression<Func<T, Guid>> Statement();
}
