using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>Identities holding nothing yet: the start of every composition, extended with <c>With</c>.</summary>
public sealed class EmptyIdentities : IIdentities
{
    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() => new None(typeof(T));
}
