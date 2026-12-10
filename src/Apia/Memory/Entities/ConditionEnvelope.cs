using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>A condition that answers as the given function does.</summary>
public abstract class ConditionEnvelope<T>(Func<Expression<Func<T, bool>>> inner) : ICondition<T>
{
    /// <summary>The condition that answers as the one given.</summary>
    public ConditionEnvelope(ICondition<T> inner) : this(inner.Statement) { }

    public Expression<Func<T, bool>> Statement() => inner();
}
