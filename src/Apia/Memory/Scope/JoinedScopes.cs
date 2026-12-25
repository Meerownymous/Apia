using Apia.Memory.Blobs;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Several scopes as one.</summary>
// The first that covers an entity decides.
// A scope for blobs themselves goes ahead of one taken from their details.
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
            // Match reads the union without boxing a None.
            // Only its class tells the scope that a blob takes from its details from a scope given for the blob itself.
#pragma warning disable STRICT1022
            var direct = answer.Match(scope => scope is not BlobScope<T>, _ => false);
#pragma warning restore STRICT1022
            // A scope given for the blob itself wins over the one taken from its details, wherever the two are in the
            // list.
            chosen = direct || Covers(answer) && !Covers(chosen)
                ? answer
                : chosen;
            // A scope given for the entity itself decides, so the others are not asked.
            if (direct)
                break;
        }
        return chosen;
    }

    private static bool Covers<T>(OneOf<IScope<T>, None> answer) => answer.Match(scope => true, _ => false);
}
