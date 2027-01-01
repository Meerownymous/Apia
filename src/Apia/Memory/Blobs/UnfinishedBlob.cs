namespace Apia.Memory.Blobs;

/// <summary>New blob that still lacks a piece, with its newest piece as raw data.</summary>
public sealed record UnfinishedBlob<TBlob>(TBlob Newest);
