namespace Timelines.Web.Routes;

/// <summary>Routes that the given function maps.</summary>
public abstract class RoutesEnvelope(Action<IEndpointRouteBuilder> inner) : IRoutes
{
    /// <summary>The routes that answer as the ones given.</summary>
    public RoutesEnvelope(IRoutes inner) : this(inner.Map) { }

    public void Map(IEndpointRouteBuilder application) => inner(application);
}
