namespace Apia.Memory.Blobs;

/// <summary>Bytes of raw data that lie next to each other, from this one on.</summary>
public sealed record RawDataRange(long From, long LengthBytes);
