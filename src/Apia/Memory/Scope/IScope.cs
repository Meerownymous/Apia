using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The rule that decides which entities can be read, saved and removed.</summary>
public interface IScope<T>
{
    /// <summary>Whether the entity may be read.</summary>
    // If not, it reads as not found.
    bool CanRead(T entity);

    /// <summary>Whether the given entity may be saved.</summary>
    bool CanWrite(T entity);

    /// <summary>Whether the given entity may be removed.</summary>
    bool CanDelete(T entity);

    /// <summary>
    /// The rule of <see cref="CanRead"/> as a condition, or <see cref="None"/> if Apia's condition language cannot
    /// express it.
    /// </summary>
    // AllIncluded means every entity, and NoneIncluded means no entity.
    OneOf<ICondition<T>, AllIncluded, NoneIncluded, None> Condition();
}
