using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes that forbid every save and removal.</summary>
public sealed class ChangeForbiddingScopes(IScopes inner) : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() =>
        inner.Scope<T>()
            .Match(
                scope =>
                    OneOf<IScope<T>, None>.FromT0(new ChangeForbiddingScope<T>(scope)),
                none => none
            );
}
