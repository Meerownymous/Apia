using System.Linq.Expressions;

namespace Apia;

/// <summary>A condition a read narrows by, as the backend answering that read is handed it.</summary>
public interface ICondition<T> where T : notnull
{
    /// <summary>The condition itself.</summary>
    Expression<Func<T, bool>> Statement();
}
