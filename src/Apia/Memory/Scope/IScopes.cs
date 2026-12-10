using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes, one for each entity type they cover.</summary>
public interface IScopes
{
    /// <summary>The scope of entities of type T, or <see cref="None"/> where the type is unrestricted.</summary>
    OneOf<IScope<T>, None> Scope<T>();

    /// <summary>Whether one of these scopes covers the given type.</summary>
    bool Covers(Type entityType);
}
