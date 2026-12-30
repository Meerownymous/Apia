using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes that don't cover any entity.</summary>
public sealed class EmptyScopes : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() => new None(typeof(T));
}
