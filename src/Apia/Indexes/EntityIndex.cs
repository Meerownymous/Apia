using System.Reflection;

namespace Apia.Indexes;

/// <summary>Index of an entity: its members, in column order.</summary>
public sealed record EntityIndex<T>(IReadOnlyList<MemberInfo> Members);
