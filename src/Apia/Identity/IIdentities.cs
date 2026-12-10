using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>
/// The identities of the entity types a memory stores, which its backend reads the ids from; the blueprints it is
/// composed of state them.
/// </summary>
public interface IIdentities
{
    /// <summary>
    /// The id of an entity of type T, stated as an expression over the entity, or <see cref="None"/> when the
    /// composition has none for T. The answer for a type holds as long as the identities do: a memory compiles it
    /// once.
    /// </summary>
    OneOf<Expression<Func<T, Guid>>, None> Identity<T>();
}
