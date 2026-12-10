using System.Linq.Expressions;
using Apia.Identity;
using OneOf;

namespace Apia.Tests.Counting;

/// <summary>The given identities, noting every type they are asked for.</summary>
public sealed class TypeNotingIdentities(IIdentities inner, List<Type> asked) : IIdentities
{
    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>()
    {
        asked.Add(typeof(T));
        return inner.Identity<T>();
    }
}
