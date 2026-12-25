namespace Timelines.Web.Routes;

/// <summary>Routes made of a function.</summary>
public abstract class RoutesEnvelope(Action<IEndpointRouteBuilder> inner) : IRoutes
{
    public RoutesEnvelope(IRoutes inner) : this(inner.Map) { }

    public void Map(IEndpointRouteBuilder application) => inner(application);
}
