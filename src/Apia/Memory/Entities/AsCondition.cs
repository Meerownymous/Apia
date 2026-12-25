using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>Condition made of a statement.</summary>
public sealed class AsCondition<T>(Expression<Func<T, bool>> statement)
    : ConditionEnvelope<T>(() => statement);
