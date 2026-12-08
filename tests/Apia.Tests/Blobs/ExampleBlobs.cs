using Apia.Blobs;
using Apia.Tests.Entities;

namespace Apia.Tests.Blobs;

/// <summary>The blob types of the example entities, shared by every backend: posters and invoice scans.</summary>
public sealed class ExampleBlobs() : BlobsEnvelope(
    new EmptyBlobs()
        .With<Poster>()
        .With<Scan>()
);
