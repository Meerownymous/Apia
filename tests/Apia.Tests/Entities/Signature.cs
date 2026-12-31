namespace Apia.Tests.Entities;

/// <summary>Signature as raw bytes.</summary>
public sealed record Signature(Guid SignatureId, byte[] Ink);
