using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>Condition made of a function.</summary>
public abstract class ConditionEnvelope<T>(Func<Expression<Func<T, bool>>> inner) : ICondition<T>
{
    /// <summary>Condition that behaves like the given one.</summary>
    public ConditionEnvelope(ICondition<T> inner) : this(inner.Statement) { }

    public Expression<Func<T, bool>> Statement() => inner();
}
