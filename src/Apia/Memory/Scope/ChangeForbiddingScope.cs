namespace Apia.Memory.Scope;

/// <summary>The given scope, which forbids every save and removal.</summary>
public sealed class ChangeForbiddingScope<T>(IScope<T> inner)
    : ScopeEnvelope<T>(inner.CanRead, _ => false, _ => false, inner.Condition);
