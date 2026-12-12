using System.Reflection;

namespace Apia.Indexes;

/// <summary>An index of an entity: the members it holds, in the order of its columns.</summary>
public sealed record EntityIndex<T>(IReadOnlyList<MemberInfo> Members);
