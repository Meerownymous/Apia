using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>Rule that gives an entity its id.</summary>
public interface IIdentity<T>
{
    /// <summary>Id of the entity.</summary>
    Guid Of(T entity);

    /// <summary>Id as an expression, such as <c>post => post.PostId</c>.</summary>
    Expression<Func<T, Guid>> Statement();
}
