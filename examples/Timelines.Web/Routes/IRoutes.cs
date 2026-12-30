namespace Timelines.Web.Routes;

/// <summary>Web addresses, each with the code that answers its requests.</summary>
public interface IRoutes
{
    /// <summary>Adds the addresses to the application.</summary>
    void Map(IEndpointRouteBuilder application);
}
