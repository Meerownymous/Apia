using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes, one for each entity they cover.</summary>
public interface IScopes
{
    /// <summary>The scope of an entity, or <see cref="None"/> where it is unrestricted.</summary>
    OneOf<IScope<T>, None> Scope<T>();

    /// <summary>Whether one of these scopes covers the given entity.</summary>
    bool Covers(Type entityType);
}
