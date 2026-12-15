using Apia.Memory.Entities;

namespace Apia.Memory.Scope;

/// <summary>Entities that everyone sees, changes and removes.</summary>
public sealed class UnrestrictedScope<T>()
    : ScopeEnvelope<T>(
        _ => true,
        () =>
            new AlwaysTrue<T>()
                .Statement()
    );
