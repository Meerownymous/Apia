using System.Text.Json;
using System.Text.Json.Serialization;
using Apia.Memory;
using Timelines.Backend;
using Timelines.Clock;
using Timelines.Web.Routes;

namespace Timelines.Web;

/// <summary>
/// The timelines of the memory as a website at the given URL. It takes every visitor's name on trust,
/// so it is a demonstration for one's own machine.
/// </summary>
public sealed class TimelineSite(IMemory memory, IClock clock, string url) : ISite
{
    private readonly WebApplication application = Application(memory, clock, url);

    public Task Open() => application.StartAsync();

    public Uri Address() => new(application.Urls.First());

    public Task Closure() => application.WaitForShutdownAsync();

    public async Task Close()
    {
        await application.StopAsync();
        await application.DisposeAsync();
    }

    private static async Task Main(string[] arguments)
    {
        var site = new TimelineSite(
            Kept(arguments),
            new SystemClock(),
            "http://127.0.0.1:5080"
        );
        await site.Open();
        Console.WriteLine($"Timelines are open at {site.Address()}");
        await site.Closure();
    }

    private static IMemory Kept(string[] arguments) =>
        arguments switch
        {
            [] => new RamTimelineMemory(),
            ["--files", var directory] => new FileTimelineMemory(directory),
            ["--postgres", var connection] => new PostgresTimelineMemory(connection, "timelines"),
            _ => throw new ArgumentException(
                "Start with no arguments, with --files <directory> or with --postgres <connection string>."
            )
        };

    private static WebApplication Application(IMemory memory, IClock clock, string url)
    {
        var builder = WebApplication.CreateBuilder(
            new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory }
        );
        builder.WebHost.UseUrls(url);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.ConfigureHttpJsonOptions(options => Tighten(options.SerializerOptions));
        var application = builder.Build();
        application.UseDefaultFiles();
        application.UseStaticFiles();
        new TimelineRoutes(memory, clock)
            .Map(application);
        new PostRoutes(memory)
            .Map(application);
        return application;
    }

    /// <summary>A request lacking a value, or naming an unknown kind, is refused before any use case sees it.</summary>
    private static void Tighten(JsonSerializerOptions options)
    {
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(
            new JsonStringEnumConverter(allowIntegerValues: false)
        );
    }
}
