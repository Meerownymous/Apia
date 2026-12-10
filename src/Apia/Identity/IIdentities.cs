using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>The identities of entity types.</summary>
public interface IIdentities
{
    /// <summary>
    /// The id of an entity of type T, stated as an expression over the entity, or <see cref="None"/> where none is
    /// known for T; the answer for a type always stays the same.
    /// </summary>
    OneOf<Expression<Func<T, Guid>>, None> Identity<T>();
}
