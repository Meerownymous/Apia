namespace Apia.Memory.Entities;

/// <summary>The conditions of a memory outside every scope, admitting every entity of every type.</summary>
public sealed class UnscopedConditions : IConditions
{
    public ICondition<T> Condition<T>() => new EveryEntity<T>();
}
