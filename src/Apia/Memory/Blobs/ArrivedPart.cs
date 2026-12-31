namespace Apia.Memory.Blobs;

/// <summary>Part that has arrived, with its size.</summary>
public sealed record ArrivedPart(int Part, long Bytes);
