using System.Linq.Expressions;

namespace Apia.Memory.Store;

/// <summary>Conditions on one entity, compiled so that they can test it.</summary>
public interface IConditions<T>
{
    /// <summary>The condition as a function that tests an entity.</summary>
    Func<T, bool> Compiled(Expression<Func<T, bool>> condition);
}
