using System.Linq.Expressions;
using Apia.Identity;

namespace Apia.Tests.Counting;

/// <summary>Id members recording each one noted, as the type it identifies and the member's text.</summary>
public sealed class RecordedIdMembers(ICollection<string> noted) : IIdMembers
{
    public void Note<T>(Expression<Func<T, Guid>> member) => noted.Add($"{typeof(T).Name}: {member}");
}
