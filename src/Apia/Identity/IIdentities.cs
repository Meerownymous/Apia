using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>The identities of entities.</summary>
public interface IIdentities
{
    /// <summary>
    /// The id of an entity, stated as an expression over it, or <see cref="None"/> where none is known; the answer
    /// always stays the same.
    /// </summary>
    OneOf<Expression<Func<T, Guid>>, None> Identity<T>();
}
