using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>A condition every entity of type T satisfies.</summary>
public sealed class EveryEntity<T>()
    : ConditionEnvelope<T>(() =>
        _ => true
    );
