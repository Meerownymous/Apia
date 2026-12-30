using System.Reflection;
using JasperFx.Core.Reflection;

namespace Apia.Postgres;

/// <summary>Whether the exact value of the member can be kept in its own column.</summary>
public sealed class IsKeptInColumn(MemberInfo member)
    : FactEnvelope(() => RoundTripsAsText(member))
{
    private static bool RoundTripsAsText(MemberInfo member)
    {
        var named = member.GetRawMemberType();
        return named == typeof(Guid)
            || named == typeof(Guid?)
            || named == typeof(string)
            || named == typeof(int)
            || named == typeof(int?)
            || named == typeof(long)
            || named == typeof(long?)
            || named == typeof(bool)
            || named == typeof(bool?)
            || named == typeof(decimal)
            || named == typeof(decimal?)
            || named == typeof(DateOnly)
            || named == typeof(DateOnly?);
    }
}
