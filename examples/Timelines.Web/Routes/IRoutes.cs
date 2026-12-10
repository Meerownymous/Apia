namespace Timelines.Web.Routes;

/// <summary>Addresses, each with the answer to a request for it.</summary>
public interface IRoutes
{
    /// <summary>Makes the application answer these addresses.</summary>
    void Map(IEndpointRouteBuilder application);
}
