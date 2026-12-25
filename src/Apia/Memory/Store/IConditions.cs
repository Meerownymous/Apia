using System.Linq.Expressions;

namespace Apia.Memory.Store;

/// <summary>Conditions on one entity, ready to test it.</summary>
public interface IConditions<T>
{
    /// <summary>Condition as a function that tests an entity.</summary>
    Func<T, bool> Compiled(Expression<Func<T, bool>> condition);
}
