using System.Linq.Expressions;
using Apia.Identity;
using OneOf;

namespace Apia.Composition;

/// <summary>The given identities as one, the later one holding for a type two of them identify.</summary>
public sealed class JoinedIdentities(params IIdentities[] given) : IIdentities
{
    private readonly IIdentities[] parts = [.. given];

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>()
    {
        // A memory may ask this on every operation: the latest part knowing T answers, allocating nothing.
        OneOf<Expression<Func<T, Guid>>, None> answer = new None(typeof(T));
        for (var index = parts.Length - 1; index >= 0 && answer.Match(static _ => false, static _ => true); index--)
            answer = parts[index].Identity<T>();
        return answer;
    }
}
