using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes, one for each kind of entity they cover.</summary>
public interface IScopes
{
    /// <summary>Scope of an entity, or <see cref="None"/> if no scope covers it.</summary>
    OneOf<IScope<T>, None> Scope<T>();
}
