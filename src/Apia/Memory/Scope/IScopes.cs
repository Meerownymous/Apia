using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes, one for each entity they cover.</summary>
public interface IScopes
{
    /// <summary>
    /// The scope of an entity, or <see cref="None"/> where no scope covers it: such an entity is visible to everyone,
    /// and a scoped branch refuses every change to it.
    /// </summary>
    OneOf<IScope<T>, None> Scope<T>();
}
