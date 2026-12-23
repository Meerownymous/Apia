namespace Apia.Memory.Scope;

/// <summary>A scope that no entity is in.</summary>
public sealed class ForbiddingScope<T>()
    : ScopeEnvelope<T>(
        _ => false,
        () => new NoneIncluded(typeof(T))
    );
