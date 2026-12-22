using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>The given statement as a condition.</summary>
public sealed class AsCondition<T>(Expression<Func<T, bool>> statement)
    : ConditionEnvelope<T>(() => statement);
