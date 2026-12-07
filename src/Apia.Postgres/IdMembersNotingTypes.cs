using System.Linq.Expressions;
using Apia.Identity;

namespace Apia.Postgres;

/// <summary>Id members that gather into the given set every entity type one is noted for.</summary>
public sealed class IdMembersNotingTypes(ISet<Type> types) : IIdMembers
{
    public void Note<T>(Expression<Func<T, Guid>> member) => types.Add(typeof(T));
}
