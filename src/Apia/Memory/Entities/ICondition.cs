using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>
/// A condition a read narrows by, as the backend answering that read is handed it; a use case passes
/// expressions to <c>Matching</c>.
/// </summary>
public interface ICondition<T>
{
    /// <summary>The condition itself.</summary>
    Expression<Func<T, bool>> Statement();
}
