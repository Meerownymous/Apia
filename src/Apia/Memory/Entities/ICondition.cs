using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>A rule that picks entities.</summary>
public interface ICondition<T>
{
    /// <summary>The condition as an expression.</summary>
    Expression<Func<T, bool>> Statement();
}
