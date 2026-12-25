using System.Reflection;

namespace Apia.Indexes;

/// <summary>A member of an entity, and the values of which it has to hold one.</summary>
public sealed record MemberValues(MemberInfo Member, IReadOnlyCollection<object> Values);
