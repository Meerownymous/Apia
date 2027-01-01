namespace Apia.Memory.Blobs;

/// <summary>Answer for a blob that still lacks a piece of its raw data.</summary>
public readonly record struct IncompleteBlob(Guid Id);
