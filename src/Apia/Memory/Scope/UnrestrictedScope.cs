using System.Linq.Expressions;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Entities that everyone sees, changes and removes.</summary>
public sealed class UnrestrictedScope<T> : IScope<T>
{
    public bool Includes(T entity) => true;

    public bool CanWrite(T entity) => true;

    public bool CanDelete(T entity) => true;

    public OneOf<Expression<Func<T, bool>>, None> Condition() =>
        new AlwaysTrue<T>()
            .Statement();
}
