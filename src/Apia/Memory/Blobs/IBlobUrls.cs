namespace Apia.Memory.Blobs;

/// <summary>Urls that send or load raw data at its storage directly, and expire.</summary>
public interface IBlobUrls
{
    /// <summary>Url that takes one part of an open upload with a PUT request, counted from zero.</summary>
    // Throws InvalidOperationException if no upload is open.
    Task<Uri> Part<TDetails>(IBlob<TDetails> blob, int part);

    /// <summary>Url that gives the raw data with a GET request.</summary>
    // Throws InvalidOperationException until the raw data is complete.
    Task<Uri> RawData<TDetails>(IBlob<TDetails> blob);
}
