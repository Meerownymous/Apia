using System.Linq.Expressions;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using OneOf;

namespace Apia.Blobs;

/// <summary>Read access to blobs over details of type TDetails, details through the given vault and raw data from the given contents.</summary>
public sealed class BlobVault<TDetails>(IVault<StoredBlob<TDetails>> details, IContents contents)
    : IVault<Blob<TDetails>>
{
    public async Task<OneOf<Blob<TDetails>, NotFound>> Entity(Guid id)
        => (await details.Entity(id)).Match<OneOf<Blob<TDetails>, NotFound>>(
            stored => Blob(stored, contents),
            missing => missing);

    public IAsyncEnumerable<Blob<TDetails>> All() => details.All().Select(stored => Blob(stored, contents));

    public IAsyncEnumerable<Blob<TDetails>> Matching(params Expression<Func<Blob<TDetails>, bool>>[] conditions)
        => throw Refusal();

    private static Blob<TDetails> Blob(StoredBlob<TDetails> stored, IContents contents)
        => new(stored.Id, stored.Details, new StoredContent(contents, stored.Content));

    /// <summary>The refusal of a condition read, which a blob type never answers.</summary>
    private static InvalidOperationException Refusal()
        => new(
            $"Blob<{typeof(TDetails).Name}> was read with a condition. A blob is read by id or as a whole and "
            + "never matched by condition: keep what a use case searches by in an entity that refers to the "
            + "blob by id, and give a scope over a blob type no condition, so that it decides by Includes.");
}
