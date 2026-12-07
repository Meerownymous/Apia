namespace Timelines.Web;

/// <summary>A website that people reach over the network while it is open.</summary>
public interface ISite
{
    /// <summary>Starts answering visitors.</summary>
    Task Open();

    /// <summary>Where visitors reach the open site.</summary>
    Uri Address();

    /// <summary>Completes when the machine asks the site to shut down.</summary>
    Task Closure();

    /// <summary>Stops answering visitors, for good.</summary>
    Task Close();
}
