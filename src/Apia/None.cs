namespace Apia;

/// <summary>
/// The answer of a lookup that found nothing, given next to the found value in a OneOf. <c>Sought</c> is the type the
/// lookup was about: the entity type of an identity, a store or a scope, the query type of a warp.
/// </summary>
/// <remarks>
/// Unpack it with Match and let the caller decide what the absence means. <see cref="Memory.Store.NotFound"/>
/// is the same answer for a read of an entity.
/// </remarks>
public readonly record struct None(Type Sought);
