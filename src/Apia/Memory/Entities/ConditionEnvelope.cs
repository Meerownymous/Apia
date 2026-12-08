using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>Answers as the given <see cref="ICondition{T}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class ConditionEnvelope<T> : ICondition<T>
{
    private readonly Func<Expression<Func<T, bool>>> inner;

    /// <summary>Answers as the given lambda does.</summary>
    public ConditionEnvelope(Func<Expression<Func<T, bool>>> inner) => this.inner = inner;

    /// <summary>Answers as the one given.</summary>
    public ConditionEnvelope(ICondition<T> inner) : this(inner.Statement) { }

    public Expression<Func<T, bool>> Statement() => inner();
}
