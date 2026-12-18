using System.Linq.Expressions;

namespace Apia.Memory.Store;

/// <summary>Conditions on one entity, each compiled into the delegate that runs it.</summary>
public interface IConditions<T>
{
    /// <summary>The condition as a delegate that an entity passes where it meets the condition.</summary>
    Func<T, bool> Compiled(Expression<Func<T, bool>> condition);
}
