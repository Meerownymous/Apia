using Apia;
using Apia.Memory.Scope;
using OneOf;

namespace SocialNetwork.UseCases;

/// <summary>The scopes of a bounded context, which may change only the given kinds of entity.</summary>
// Every other entity can only be read.
public sealed class ContextScopes(params Type[] own) : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() =>
        own.Contains(typeof(T))
            ? new UnrestrictedScope<T>()
            : new ChangeForbiddingScope<T>(
                new UnrestrictedScope<T>()
            );
}
