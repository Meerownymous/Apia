namespace Timelines.Web.Routes;

/// <summary>Answers as the given <see cref="IRoutes"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class RoutesEnvelope : IRoutes
{
    private readonly Action<IEndpointRouteBuilder> inner;

    /// <summary>Answers as the given lambda does.</summary>
    public RoutesEnvelope(Action<IEndpointRouteBuilder> inner) => this.inner = inner;

    /// <summary>Answers as the one given.</summary>
    public RoutesEnvelope(IRoutes inner) : this(inner.Map) { }

    public void Map(IEndpointRouteBuilder application) => inner(application);
}
