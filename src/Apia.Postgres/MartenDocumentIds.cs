using System.Linq.Expressions;
using Apia.Identity;
using Marten;

// Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>The document ids of a Marten store being configured, set to each member noted.</summary>
public sealed class MartenDocumentIds(StoreOptions options) : IIdMembers
{
    public void Note<T>(Expression<Func<T, Guid>> member)
        => options.Schema.For<T>().Identity(
            Expression.Lambda<Func<T, object>>(Expression.Convert(member.Body, typeof(object)), member.Parameters)
        );
}
