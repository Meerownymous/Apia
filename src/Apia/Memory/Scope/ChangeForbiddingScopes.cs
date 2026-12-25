using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The given scopes, which forbid every save and removal.</summary>
public sealed class ChangeForbiddingScopes(IScopes inner) : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() =>
        inner.Scope<T>()
            .Match(
                // C# does not convert an interface to a union by itself, so FromT0 does it.
                scope =>
                    OneOf<IScope<T>, None>.FromT0(
                        new ChangeForbiddingScope<T>(scope)
                    ),
                none => none
            );
}
