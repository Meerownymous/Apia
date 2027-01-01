using Azure.Storage.Blobs;

namespace Apia.Azure;

/// <summary>Container that a browser sends files to and loads them from, with URLs that stay valid for this time.</summary>
/// <remarks>The client of the container must know the key of the account, because the key signs the URLs.</remarks>
public sealed record AzureTransfer(BlobContainerClient Container, TimeSpan ValidFor);
