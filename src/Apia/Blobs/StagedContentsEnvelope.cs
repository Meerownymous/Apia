using OneOf;

namespace Apia.Blobs;

/// <summary>The raw data a branch staged, kept and removed as the staged contents given.</summary>
public abstract class StagedContentsEnvelope : IStagedContents
{
    private readonly IStagedContents inner;

    /// <summary>The staged contents that answer as the ones given.</summary>
    public StagedContentsEnvelope(IStagedContents inner) => this.inner = inner;

    public Task<IContent> Content<T>(Guid blob, Stream raw) => inner.Content<T>(blob, raw);

    public OneOf<Guid, None> Location<T>(Guid blob) => inner.Location<T>(blob);

    public void Release(Guid location) => inner.Release(location);

    public Task Tidy() => inner.Tidy();

    public Task Discard() => inner.Discard();
}
