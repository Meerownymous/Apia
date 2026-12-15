namespace Apia.Memory.Scope;

/// <summary>The entities of the given scope, none of which may be saved or removed.</summary>
public sealed class ChangeForbiddingScope<T>(IScope<T> inner)
    : ScopeEnvelope<T>(inner.Includes, _ => false, _ => false, inner.Condition);
