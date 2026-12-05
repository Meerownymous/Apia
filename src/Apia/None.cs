namespace Apia;

/// <summary>The answer of a lookup that found nothing, given next to the found value in a OneOf.</summary>
/// <remarks>
/// Unpack it with Match and let the caller decide what the absence means. <see cref="Memory.Store.NotFound"/>
/// is the same answer for a read of an entity.
/// </remarks>
public readonly record struct None;
