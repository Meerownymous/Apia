using Apia.Memory.Blobs;
using Apia.Test.Shared.Seeding;

namespace Apia.Tests.Seeding;

/// <summary>Part to plant with a PUT request to its url.</summary>
public sealed class DirectPartSeed<TDetails>(HttpClient browser, IBlobUrls urls, Guid blobId, int part, byte[] raw)
    : PlantableEnvelope(async branch =>
    {
        var blob = await branch.Entities<IBlob<TDetails>>()
            .EntityOrThrow(blobId);
        var url = await urls.UploadUrl(blob, part);
        using var answer = await browser.PutAsync(
            url,
            new ByteArrayContent(raw)
        );
        answer.EnsureSuccessStatusCode();
    });
