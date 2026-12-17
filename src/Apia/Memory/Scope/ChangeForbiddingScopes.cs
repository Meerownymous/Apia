using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The entities of the given scopes, none of which may be saved or removed.</summary>
public sealed class ChangeForbiddingScopes(IScopes inner) : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() =>
        inner.Scope<T>()
            .Match(
                // A scope is an interface, which becomes a union only through FromT0.
                scope =>
                    OneOf<IScope<T>, None>.FromT0(
                        new ChangeForbiddingScope<T>(scope)
                    ),
                none => none
            );
}
