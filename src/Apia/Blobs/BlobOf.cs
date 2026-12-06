using Apia.Memory.Store;
using Apia.Memory.Vault;

namespace Apia.Blobs;

/// <summary>The blob type <see cref="Blob{T}"/> over details of type TDetails.</summary>
public sealed class BlobOf<TDetails> : IBlobType<Blob<TDetails>>
{
    public IStore<Blob<TDetails>> Store(IStores stores, IContents contents, IStagedContents staged)
        => new BlobStore<TDetails>(stores.Store<StoredBlob<TDetails>>(), contents, staged);

    public IVault<Blob<TDetails>> Vault(IVaults vaults, IContents contents)
        => new BlobVault<TDetails>(vaults.Vault<StoredBlob<TDetails>>(), contents);

    public async Task<Blob<TDetails>> Staged(Blob<TDetails> blob, IStagedContents staged)
    {
        await using var raw = await blob.Content.Stream();
        return blob with { Content = await staged.Content<Blob<TDetails>>(blob.Id, raw) };
    }
}
