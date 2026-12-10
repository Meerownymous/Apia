using Apia.Memory.Vault;

namespace Apia.Blobs;

/// <summary>The given vaults, a blob type's vault reading its details through them and its raw data from the given contents.</summary>
public sealed class BlobVaults(IBlobs blobs, IContents contents, IVaults inner) : IVaults
{
    public IVault<T> Vault<T>() =>
        blobs.Type<T>()
            .Match(
                type => type.Vault(inner, contents),
                _ => inner.Vault<T>()
            );
}
