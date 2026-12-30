namespace Apia.Memory.Entities;

/// <summary>Condition that no entity satisfies.</summary>
public sealed class AlwaysFalse<T>()
    : ConditionEnvelope<T>(() =>
        _ => false
    );
