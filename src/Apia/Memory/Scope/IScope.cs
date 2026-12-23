using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The rule which entities are visible, writable and deletable.</summary>
public interface IScope<T>
{
    /// <summary>Whether the given entity may be read; one that may not reads as not found.</summary>
    bool CanRead(T entity);

    /// <summary>Whether the given entity may be saved.</summary>
    bool CanWrite(T entity);

    /// <summary>Whether the given entity may be removed.</summary>
    bool CanDelete(T entity);

    /// <summary>
    /// The rule of <see cref="CanRead"/> as a condition, as all or as none, or <see cref="None"/> where it lies outside
    /// Apia's condition language.
    /// </summary>
    OneOf<ICondition<T>, AllIncluded, NoneIncluded, None> Condition();
}
