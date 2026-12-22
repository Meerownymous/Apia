using Apia.Memory.Blobs;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The given scopes as one, where the first that covers an entity decides.</summary>
public sealed class JoinedScopes(params IScopes[] given) : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>()
    {
        var chosen = OneOf<IScope<T>, None>.FromT1(
            new None(typeof(T))
        );
        foreach (var scopes in given)
        {
            var answer = scopes.Scope<T>();
            // Match reads the union without boxing the None it may hold.
            // A scope that a blob takes from its details gives way to a given one, and its class alone tells it.
#pragma warning disable STRICT1022
            var direct = answer.Match(scope => scope is not BlobScope<T>, _ => false);
#pragma warning restore STRICT1022
            // A scope given for a blob comes ahead of the one the blob takes from its details, wherever it stands.
            chosen = direct || Covers(answer) && !Covers(chosen)
                ? answer
                : chosen;
            // A scope given for the entity itself decides, so the rest need not be asked.
            if (direct)
                break;
        }
        return chosen;
    }

    /// <summary>Whether the answer holds a scope.</summary>
    private static bool Covers<T>(OneOf<IScope<T>, None> answer) => answer.Match(scope => true, _ => false);
}
