namespace Timelines.Web;

/// <summary>A site made of the given functions.</summary>
public abstract class SiteEnvelope(Func<Task> open, Func<Uri> address, Func<Task> closure, Func<Task> close) : ISite
{
    /// <summary>The site that behaves as the given one.</summary>
    public SiteEnvelope(ISite inner) : this(inner.Open, inner.Address, inner.Closure, inner.Close) { }

    public Task Open() => open();

    public Uri Address() => address();

    public Task Closure() => closure();

    public Task Close() => close();
}
