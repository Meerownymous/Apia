using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>A condition whose statement the given function makes.</summary>
public abstract class ConditionEnvelope<T>(Func<Expression<Func<T, bool>>> inner) : ICondition<T>
{
    /// <summary>The condition that behaves as the given one.</summary>
    public ConditionEnvelope(ICondition<T> inner) : this(inner.Statement) { }

    public Expression<Func<T, bool>> Statement() => inner();
}
