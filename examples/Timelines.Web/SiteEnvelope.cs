namespace Timelines.Web;

/// <summary>A site that answers as the given functions do.</summary>
public abstract class SiteEnvelope(Func<Task> open, Func<Uri> address, Func<Task> closure, Func<Task> close) : ISite
{
    /// <summary>The site that answers as the one given.</summary>
    public SiteEnvelope(ISite inner) : this(inner.Open, inner.Address, inner.Closure, inner.Close) { }

    public Task Open() => open();

    public Uri Address() => address();

    public Task Closure() => closure();

    public Task Close() => close();
}
