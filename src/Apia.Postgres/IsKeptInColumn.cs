using System.Reflection;
using JasperFx.Core.Reflection;

namespace Apia.Postgres;

/// <summary>The fact that a column of its own can keep the exact value of the member.</summary>
public sealed class IsKeptInColumn(MemberInfo member)
    : FactEnvelope(() => HoldsItsText(member))
{
    /// <summary>Whether Postgres reads the value of the member from its text without any change.</summary>
    // Postgres rounds a time to microseconds, while .NET is more exact. An enum may be stored as a number or as a text.
    private static bool HoldsItsText(MemberInfo member)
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
