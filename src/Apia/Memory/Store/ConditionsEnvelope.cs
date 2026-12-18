using System.Linq.Expressions;

namespace Apia.Memory.Store;

/// <summary>Conditions that compile as the given function does.</summary>
public abstract class ConditionsEnvelope<T>(Func<Expression<Func<T, bool>>, Func<T, bool>> conditionAsDelegate)
    : IConditions<T>
{
    /// <summary>The conditions that compile as the ones given.</summary>
    public ConditionsEnvelope(IConditions<T> inner) : this(inner.Compiled) { }

    public Func<T, bool> Compiled(Expression<Func<T, bool>> condition) => conditionAsDelegate(condition);
}
