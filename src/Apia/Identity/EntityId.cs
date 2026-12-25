using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>Id of an entity, as expression and as function.</summary>
public sealed record EntityId<T>(Expression<Func<T, Guid>> Expression, Func<T, Guid> EntityAsId);
