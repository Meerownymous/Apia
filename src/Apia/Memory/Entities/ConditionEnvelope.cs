using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>Answers as the given <see cref="ICondition{T}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class ConditionEnvelope<T>(Func<Expression<Func<T, bool>>> inner) : ICondition<T>
{
    /// <summary>Answers as the one given.</summary>
    public ConditionEnvelope(ICondition<T> inner) : this(inner.Statement) { }

    public Expression<Func<T, bool>> Statement() => inner();
}
