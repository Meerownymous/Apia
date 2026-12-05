using System.Linq.Expressions;

namespace Apia.Memory.Vault;

/// <summary>A condition every entity of type T satisfies.</summary>
public sealed class EveryEntity<T> : ICondition<T>
{
    public Expression<Func<T, bool>> Statement() => entity => true;
}
