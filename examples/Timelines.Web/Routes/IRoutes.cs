namespace Timelines.Web.Routes;

/// <summary>Web addresses, each with the code that answers a request.</summary>
public interface IRoutes
{
    /// <summary>Adds these addresses to the application.</summary>
    void Map(IEndpointRouteBuilder application);
}
