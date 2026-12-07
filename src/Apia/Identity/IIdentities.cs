using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>
/// The identities of the stored entity types, given to a memory when it is composed and shared by every
/// backend; start from <see cref="EmptyIdentities"/> and add one per type with <c>With</c>, or list one
/// <see cref="IdentityFor{TEntity}"/> per type.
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
