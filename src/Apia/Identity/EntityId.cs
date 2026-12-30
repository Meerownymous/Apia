using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>Id of an entity, as an expression and as a function.</summary>
public sealed record EntityId<T>(Expression<Func<T, Guid>> Expression, Func<T, Guid> EntityAsId);
