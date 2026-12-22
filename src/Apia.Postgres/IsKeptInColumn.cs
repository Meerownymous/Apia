using System.Reflection;

namespace Apia.Postgres;

/// <summary>The fact that a column of its own holds the member exactly as the document does.</summary>
public sealed class IsKeptInColumn(MemberInfo member)
    : FactEnvelope(() => HoldsItsText(member))
{
    /// <summary>Whether Postgres reads the text of the member in the document as the very value it stands for.</summary>
    // Postgres rounds a time to the microsecond where .NET counts further, and an enum is a number or a text by choice.
    private static bool HoldsItsText(MemberInfo member)
    {
        // .NET tells a property from a field by its class alone.
#pragma warning disable STRICT1021, STRICT1022
        var named = member is PropertyInfo property ? property.PropertyType : ((FieldInfo)member).FieldType;
#pragma warning restore STRICT1021, STRICT1022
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
