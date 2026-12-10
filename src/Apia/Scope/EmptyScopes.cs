using OneOf;

namespace Apia.Scope;

/// <summary>Scopes holding nothing yet: the start of every composition, extended with <c>With</c>.</summary>
public sealed class EmptyScopes : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() => new None(typeof(T));

    public bool Covers(Type entityType) => false;
}
