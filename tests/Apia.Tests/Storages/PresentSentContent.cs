using Apia.Memory.Blobs;
using Xunit.Sdk;

namespace Apia.Tests.Storages;

/// <summary>Content of a file in the storage, which fails the test if the file is not there.</summary>
public sealed class PresentSentContent(IStorage storage, Guid id)
    : ContentEnvelope(
        async () =>
        {
            var content = await ContentOrFail(storage, id);
            return await content.RawData();
        },
        async (contents, location) =>
        {
            var content = await ContentOrFail(storage, id);
            await content.WriteTo(contents, location);
        }
    )
{
    private static Task<IContent> ContentOrFail(IStorage storage, Guid id) =>
        storage.SentContent(id)
            .Match(
                content => content,
                missing => throw new XunitException($"There is no file with the id {missing.Id}.")
            );
}
