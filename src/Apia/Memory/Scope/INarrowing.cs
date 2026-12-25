using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The limit that a scope puts on the reads of one entity.</summary>
public interface INarrowing<T>
{
    /// <summary>
    /// The condition that each entity has to satisfy, or <see cref="AllIncluded"/> if there is no limit.
    /// </summary>
    OneOf<ICondition<T>, AllIncluded> Condition();
}
