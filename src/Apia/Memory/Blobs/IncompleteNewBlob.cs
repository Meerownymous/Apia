using Apia.Memory.Scope;

namespace Apia.Memory.Blobs;

/// <summary>New blob that still lacks a piece, with its newest piece as raw data, or nothing if the scopes hide it.</summary>
public delegate IReadOnlyCollection<TBlob> IncompleteNewBlob<out TBlob>(IScopes scopes);
