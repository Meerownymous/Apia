namespace Timelines.Web;

/// <summary>Site made of functions.</summary>
public abstract class SiteEnvelope(Func<Task> open, Func<Uri> address, Func<Task> closure, Func<Task> close) : ISite
{
    public SiteEnvelope(ISite inner) : this(inner.Open, inner.Address, inner.Closure, inner.Close) { }

    public Task Open() => open();

    public Uri Address() => address();

    public Task Closure() => closure();

    public Task Close() => close();
}
