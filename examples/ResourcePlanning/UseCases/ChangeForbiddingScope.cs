using System.Linq.Expressions;
using Apia;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace ResourcePlanning.UseCases;

/// <summary>Entities that everyone sees and nobody changes.</summary>
public sealed class ChangeForbiddingScope<T> : IScope<T>
{
    public bool Includes(T entity) => true;

    public bool CanWrite(T entity) => false;

    public bool CanDelete(T entity) => false;

    public OneOf<Expression<Func<T, bool>>, None> Condition() =>
        new AlwaysTrue<T>()
            .Statement();
}
