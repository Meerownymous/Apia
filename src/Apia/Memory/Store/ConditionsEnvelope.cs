using System.Linq.Expressions;

namespace Apia.Memory.Store;

/// <summary>Conditions that the given function compiles.</summary>
public abstract class ConditionsEnvelope<T>(Func<Expression<Func<T, bool>>, Func<T, bool>> conditionAsDelegate)
    : IConditions<T>
{
    /// <summary>Conditions that behave as the given ones.</summary>
    public ConditionsEnvelope(IConditions<T> inner) : this(inner.Compiled) { }

    public Func<T, bool> Compiled(Expression<Func<T, bool>> condition) => conditionAsDelegate(condition);
}
