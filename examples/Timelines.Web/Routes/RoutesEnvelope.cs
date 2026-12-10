namespace Timelines.Web.Routes;

/// <summary>Answers as the given <see cref="IRoutes"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class RoutesEnvelope(Action<IEndpointRouteBuilder> inner) : IRoutes
{
    /// <summary>Answers as the one given.</summary>
    public RoutesEnvelope(IRoutes inner) : this(inner.Map) { }

    public void Map(IEndpointRouteBuilder application) => inner(application);
}
