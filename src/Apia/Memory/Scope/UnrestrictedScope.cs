namespace Apia.Memory.Scope;

/// <summary>A scope that lets everyone see, change and remove every entity.</summary>
public sealed class UnrestrictedScope<T>()
    : ScopeEnvelope<T>(
        _ => true,
        () => new AllIncluded(typeof(T))
    );
