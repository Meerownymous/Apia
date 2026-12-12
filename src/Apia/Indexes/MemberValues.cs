using System.Reflection;

namespace Apia.Indexes;

/// <summary>A member of an entity and the values asked of it, one of which it is to hold.</summary>
public sealed record MemberValues(MemberInfo Member, IReadOnlyCollection<object> Values);
