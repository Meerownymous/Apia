using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>A condition on entities of type T.</summary>
public interface ICondition<T>
{
    /// <summary>The condition as an expression.</summary>
    Expression<Func<T, bool>> Statement();
}
