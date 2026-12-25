using System.Reflection;

namespace Apia.Indexes;

/// <summary>Member of an entity, and the values it may have.</summary>
public sealed record MemberValues(MemberInfo Member, IReadOnlyCollection<object> Values);
