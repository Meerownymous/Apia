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
    /// The rule of <see cref="CanRead"/> in Apia's condition language, or <see cref="None"/> where it lies outside
    /// the language, as every rule over an <see cref="Blobs.IBlob{T}"/> does.
    /// </summary>
    OneOf<ICondition<T>, AllIncluded, NoneIncluded, None> Condition();
}
