using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>How far a read of one entity is narrowed.</summary>
public interface INarrowing<T>
{
    /// <summary>
    /// The condition that the entities of the read meet, or <see cref="AllIncluded"/> where every entity belongs to it.
    /// </summary>
    OneOf<ICondition<T>, AllIncluded> Condition();
}
