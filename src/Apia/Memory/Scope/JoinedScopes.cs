using Apia.Memory.Blobs;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Several scopes as one.</summary>
// The first scope that covers an entity decides. A scope for the blobs themselves takes precedence over one taken from
// their details.
public sealed class JoinedScopes(params IScopes[] given) : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>()
    {
        var chosen = OneOf<IScope<T>, None>.FromT1(new None(typeof(T)));
        foreach (var scopes in given)
        {
            var answer = scopes.Scope<T>();
#pragma warning disable SNIP1022_ClassQuestion
            var direct = answer.Match(scope => scope is not BlobScope<T>, _ => false);
#pragma warning restore SNIP1022_ClassQuestion
            chosen = direct || Covers(answer) && !Covers(chosen)
                ? answer
                : chosen;
            if (direct)
                break;
        }
        return chosen;
    }

    private static bool Covers<T>(OneOf<IScope<T>, None> answer) => answer.Match(scope => true, _ => false);
}
