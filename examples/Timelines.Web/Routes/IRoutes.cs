using Timelines.UseCases.Timelines.TimelineListing;
using Timelines.UseCases.Timelines.TimelinePosting;
namespace Timelines.Web.Routes;

/// <summary>A set of addresses a website answers.</summary>
public interface IRoutes
{
    /// <summary>Makes the application answer these addresses.</summary>
    void Map(IEndpointRouteBuilder application);
}
