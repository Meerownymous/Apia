using System.Linq.Expressions;
using Marten;
using Marten.Schema;

// Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>
/// The policy that indexes a member of an entity, which speeds the conditions on it: <c>new
/// MemberIndexingPolicy&lt;Post&gt;(post => post.AuthorId)</c>.
/// </summary>
public sealed class MemberIndexingPolicy<T>(Expression<Func<T, object?>> member) : IDocumentPolicy
{
    public void Apply(DocumentMapping mapping)
    {
        if (mapping is DocumentMapping<T> ownMapping)
            ownMapping.Index(member);
    }
}
