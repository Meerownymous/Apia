using Apia.Memory.Blobs;
using Apia.Test.Shared.Planting;

namespace Apia.Tests.Storages;

/// <summary>Blob to plant, whose raw data the browser sends to the storage.</summary>
public sealed class PlantableSentFile<TDetails>(TDetails details, byte[] rawData, IStorage storage, HttpClient browser)
    : PlantableEnvelope(async branch =>
        {
            var sending = storage.SendingPlace(
                TimeSpan.FromMinutes(5)
            );
            using var body = new FileBody(rawData);
            using var answer = await browser.PutAsync(sending.Url, body);
            answer.EnsureSuccessStatusCode();
            await branch.SaveBlob(
                details,
                new PresentSentContent(storage, sending.Id)
            );
        }
    );
