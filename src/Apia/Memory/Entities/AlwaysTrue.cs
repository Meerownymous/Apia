using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>A condition that every entity satisfies.</summary>
public sealed class AlwaysTrue<T>()
    : ConditionEnvelope<T>(() =>
        _ => true
    );
