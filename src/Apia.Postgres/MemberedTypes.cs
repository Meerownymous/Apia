using System.Linq.Expressions;
using Apia.Identity;

namespace Apia.Postgres;

/// <summary>The entity types an id member was noted for, gathered into the given set.</summary>
public sealed class MemberedTypes(ISet<Type> types) : IIdMembers
{
    public void Note<T>(Expression<Func<T, Guid>> member) => types.Add(typeof(T));
}
