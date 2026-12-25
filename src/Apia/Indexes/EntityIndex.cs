using System.Reflection;

namespace Apia.Indexes;

/// <summary>An index of an entity: its members, in the order of the index columns.</summary>
public sealed record EntityIndex<T>(IReadOnlyList<MemberInfo> Members);
