namespace Apia;

/// <summary>
/// The answer of a lookup that found nothing: <c>Sought</c> is the type it was about, the entity type of an identity,
/// a store or a scope, the query type of a warp.
/// </summary>
public readonly record struct None(Type Sought);
