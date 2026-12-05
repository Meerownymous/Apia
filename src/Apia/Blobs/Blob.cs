namespace Apia.Blobs;

/// <summary>
/// An entity of opaque raw data of any size, with the details a use case keeps about it. Each details type
/// makes a blob type of its own, so a scope holds per kind of blob. Other entities refer to a blob by its id,
/// and it stands until a use case deletes it. A blob is saved and deleted through a branch and read through
/// its vault by id or as a whole; a condition read of a blob type is refused.
/// </summary>
public sealed record Blob<T>(Guid Id, T Details, IContent Content);
