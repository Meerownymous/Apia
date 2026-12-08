namespace Apia.Memory.Store;

/// <summary>A read's answer for an id the memory holds nothing under, naming that <c>Id</c>.</summary>
/// <remarks>
/// Unpack it with Match and let the use case decide: create the entity, or tell the caller it does not exist.
/// Read by id through a branch, the absence is remembered, and the commit answers Stale when an entity arrives
/// under that id meanwhile. Use that to keep a name or a seat to one holder: read the id the contested thing
/// derives, and save the claim when it is absent.
/// </remarks>
public readonly record struct NotFound(Guid Id);
