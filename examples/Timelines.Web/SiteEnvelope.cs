namespace Timelines.Web;

/// <summary>A site that answers as the one given.</summary>
public abstract class SiteEnvelope(ISite inner) : ISite
{
    public Task Open() => inner.Open();

    public Uri Address() => inner.Address();

    public Task Closure() => inner.Closure();

    public Task Close() => inner.Close();
}
