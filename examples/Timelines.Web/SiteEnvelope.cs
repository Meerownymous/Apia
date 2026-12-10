namespace Timelines.Web;

/// <summary>Answers as the given <see cref="ISite"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class SiteEnvelope(ISite inner) : ISite
{
    public Task Open() => inner.Open();

    public Uri Address() => inner.Address();

    public Task Closure() => inner.Closure();

    public Task Close() => inner.Close();
}
