namespace Timelines.Web;

/// <summary>A website that visitors can use while it is open.</summary>
public interface ISite
{
    /// <summary>Opens the site for visitors.</summary>
    Task Open();

    /// <summary>The address of the open site.</summary>
    Uri Address();

    /// <summary>Waits until the machine asks the site to shut down.</summary>
    Task Closure();

    /// <summary>Closes the site for good.</summary>
    Task Close();
}
