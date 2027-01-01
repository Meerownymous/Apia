using System.Reflection;
using System.Text.Json.Serialization;
using Marten;

namespace Apia.Postgres;

/// <summary>Whether the member is written as a text that Postgres reads as the same moment.</summary>
public sealed class IsWrittenAsMoment(ISerializer serializer, MemberInfo member)
    : FactEnvelope(() =>
        !member.IsDefined(typeof(JsonConverterAttribute))
            && serializer.ToJson(DateTimeOffset.UnixEpoch) == "\"1970-01-01T00:00:00+00:00\""
    );
