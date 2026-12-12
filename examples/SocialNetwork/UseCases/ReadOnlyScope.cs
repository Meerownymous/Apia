using System.Linq.Expressions;
using Apia;
using Apia.Memory.Scope;
using OneOf;

namespace SocialNetwork.UseCases;

/// <summary>Entities that are all visible, and none of which may be saved or removed.</summary>
public sealed class ReadOnlyScope<T>() : IScope<T>
{
    public bool Includes(T entity) => true;

    public bool CanWrite(T entity) => false;

    public bool CanDelete(T entity) => false;

    public OneOf<Expression<Func<T, bool>>, None> Condition() => (Expression<Func<T, bool>>)(entity => true);
}
