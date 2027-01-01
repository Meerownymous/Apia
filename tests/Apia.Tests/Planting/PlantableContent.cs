using Apia.Memory.Blobs;
using Apia.Test.Shared.Planting;

namespace Apia.Tests.Planting;

/// <summary>Blob to plant, with this content.</summary>
public sealed class PlantableContent<TDetails>(TDetails details, IContent content)
    : PlantableEnvelope(branch => branch.Save<IBlob<TDetails>>(new AsBlob<TDetails>(details, content)));
