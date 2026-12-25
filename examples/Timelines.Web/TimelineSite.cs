using Apia.File;
using Apia.Memory;
using Apia.Postgres;
using Apia.Ram;
using System.Text.Json;
using System.Text.Json.Serialization;
using Timelines.Memory;
using Timelines.Web.Routes;

namespace Timelines.Web;

/// <summary>A website at the given URL that shows the timelines in the memory.</summary>
// It asks for no password and believes the name that a visitor gives.
public sealed class TimelineSite : SiteEnvelope
{
    /// <summary>The website at the given URL, built when it opens.</summary>
    public TimelineSite(IMemory memory, Func<DateTime> now, string url)
        : this(
            new Lazy<WebApplication>(() => Application(memory, now, url))
        )
    {
    }

    private TimelineSite(Lazy<WebApplication> application)
        : base(
            () => application.Value.StartAsync(),
            () =>
                new Uri(
                    application.Value.Urls.First()
                ),
            () => application.Value.WaitForShutdownAsync(),
            async () =>
            {
                await application.Value.StopAsync();
                await application.Value.DisposeAsync();
            }
        )
    {
    }

    private static async Task Main(string[] arguments)
    {
        var site = new TimelineSite(
            Kept(arguments),
            () => DateTime.UtcNow,
            "http://127.0.0.1:5080"
        );
        await site.Open();
        Console.WriteLine($"Timelines are open at {site.Address()}");
        await site.Closure();
    }

    private static IMemory Kept(string[] arguments) =>
        arguments switch
        {
            [] => new RamMemory(new TimelineBlueprint()),
            ["--files", var directory] =>
                new FileMemory(
                    directory,
                    new TimelineBlueprint()
                ),
            ["--postgres", var connection] =>
                new PostgresMemory(
                    connection,
                    "timelines",
                    new TimelineBlueprint()
                ),
            _ => throw new ArgumentException(
                "Start with no arguments, with --files <directory> or with --postgres <connection string>."
            )
        };

    private static WebApplication Application(IMemory memory, Func<DateTime> now, string url)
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
        new TimelineRoutes(memory, now)
            .Map(application);
        new PostRoutes(memory, now)
            .Map(application);
        return application;
    }

    /// <summary>Makes a request fail if a value is missing or its kind is unknown.</summary>
    private static void Tighten(JsonSerializerOptions options)
    {
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(
            new JsonStringEnumConverter(allowIntegerValues: false)
        );
    }
}
