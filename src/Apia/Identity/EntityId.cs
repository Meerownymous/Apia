using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>The id of an entity, as an expression over it and as a function of it.</summary>
public sealed record EntityId<T>(Expression<Func<T, Guid>> Expression, Func<T, Guid> EntityAsId);
