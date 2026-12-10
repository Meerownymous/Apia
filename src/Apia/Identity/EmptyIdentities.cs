using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>Identities that know no type.</summary>
public sealed class EmptyIdentities : IIdentities
{
    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() => new None(typeof(T));
}
