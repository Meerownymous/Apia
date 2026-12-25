namespace Apia.Memory.Scope;

/// <summary>A scope that includes no entity and allows no change.</summary>
public sealed class ForbiddingScope<T>()
    : ScopeEnvelope<T>(
        _ => false,
        () => new NoneIncluded(typeof(T))
    );
