using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>The members entity types keep their ids in, told one type at a time.</summary>
public interface IIdMembers
{
    /// <summary>Takes note that entities of type T keep their id in the member the expression reads.</summary>
    void Note<T>(Expression<Func<T, Guid>> member);
}
