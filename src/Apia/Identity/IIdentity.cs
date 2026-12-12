using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>The id of an entity.</summary>
public interface IIdentity<T>
{
    /// <summary>The id of the given entity, which stays the same for the entity's life and is never all zeroes.</summary>
    Guid Of(T entity);

    /// <summary>The identity as an expression over the entity, a member where the entity holds its id in one.</summary>
    Expression<Func<T, Guid>> Statement();
}
