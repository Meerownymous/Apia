using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>Rule that picks entities.</summary>
public interface ICondition<T>
{
    /// <summary>Condition as an expression.</summary>
    Expression<Func<T, bool>> Statement();
}
