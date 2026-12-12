using Apia;
using Apia.Memory.Scope;
using OneOf;

namespace SocialNetwork.UseCases;

/// <summary>The scopes of a bounded context: the given entities unrestricted, every other entity read only.</summary>
public sealed class ContextScopes(params Type[] own) : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() =>
        own.Contains(typeof(T))
            ? new UnrestrictedScope<T>()
            : new ChangeForbiddingScope<T>(
                new UnrestrictedScope<T>()
            );
}
