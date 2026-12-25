using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Limit a scope puts on the reads of one entity.</summary>
public interface INarrowing<T>
{
    /// <summary>Condition each entity has to satisfy, or <see cref="AllIncluded"/> without a limit.</summary>
    OneOf<ICondition<T>, AllIncluded> Condition();
}
