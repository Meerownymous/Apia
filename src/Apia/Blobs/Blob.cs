namespace Apia.Blobs;

/// <summary>An entity of opaque raw data of any size, streamed in and out, with the details a use case keeps about it.</summary>
/// <remarks>
/// Each details type makes a blob type of its own, named at composition with <c>new EmptyBlobs().With&lt;TDetails&gt;()</c>,
/// so a scope holds per kind of blob. A blob stands on its own: other entities refer to it by id, and it goes only
/// when a use case deletes it. Save and delete it through a branch, read it through its vault by id or as a whole,
/// and keep what a use case searches by in an entity that refers to it. Hand raw data in as a
/// <see cref="GivenContent"/>; a blob read back opens its raw data as a fresh stream on every call.
/// </remarks>
public sealed record Blob<T>(Guid Id, T Details, IContent Content);
