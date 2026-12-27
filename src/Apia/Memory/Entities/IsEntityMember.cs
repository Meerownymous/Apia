using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>Whether the expression names one member of its entity, as <c>post.PostId</c> does.</summary>
public sealed class IsEntityMember(Expression expression)
    : FactEnvelope(() => new EntityMembers(expression).Count == 1);
