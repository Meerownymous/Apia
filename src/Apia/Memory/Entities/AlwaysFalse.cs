namespace Apia.Memory.Entities;

/// <summary>A condition no entity satisfies.</summary>
public sealed class AlwaysFalse<T>()
    : ConditionEnvelope<T>(() =>
        _ => false
    );
