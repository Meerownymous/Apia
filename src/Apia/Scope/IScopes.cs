using OneOf;

namespace Apia.Scope;

/// <summary>
/// The scopes a scoped memory was composed with, one per entity type; start from <see
/// cref="EmptyScopes"/> and add one per type with <c>With</c>.
/// </summary>
public interface IScopes
{
    /// <summary>
    /// The scope given for entities of type T, or <see cref="None"/> when none was given, and the type is then
    /// unrestricted.
    /// </summary>
    OneOf<IScope<T>, None> Scope<T>();

    /// <summary>Whether a scope was given for entities of the given type.</summary>
    bool Covers(Type entityType);
}
