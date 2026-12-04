using System.Linq.Expressions;

namespace Apia.Memory.Vault;

/// <summary>A condition a read narrows by, as the backend answering that read is handed it.</summary>
public interface ICondition<T>
{
    /// <summary>The condition itself.</summary>
    Expression<Func<T, bool>> Statement();
}
