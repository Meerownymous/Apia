using Apia.File;
using Apia.Memory;
using Apia.Postgres;
using Apia.Ram;
using Npgsql;
using System.Text.Json;
using System.Text.Json.Serialization;
using Timelines.Backend;
using Timelines.Web.Routes;

namespace Timelines.Web;

/// <summary>The timelines of the memory as a website at the given URL, which takes every visitor's name on trust.</summary>
public sealed class TimelineSite : SiteEnvelope
{
    private const string SCHEMA = "timelines";
    private const int POOL_SIZE = 12;

    /// <summary>The timelines at the given URL, built when the site opens.</summary>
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
            [] =>
                new RamMemory(
                    new TimelineBlueprint(new RamContents())
                ),
            ["--files", var directory] =>
                new FileMemory(
                    directory,
                    new TimelineBlueprint(
                        new FileContents(
                            Path.Combine(directory, "contents")
                        )
                    )
                ),
            ["--postgres", var connection] =>
                new PostgresMemory(
                    Pooled(connection),
                    SCHEMA,
                    new TimelineBlueprint(
                        new PostgresContents(
                            Pooled(connection),
                            SCHEMA
                        )
                    )
                ),
            _ => throw new ArgumentException(
                "Start with no arguments, with --files <directory> or with --postgres <connection string>."
            )
        };

    /// <summary>The connection string with a bounded pool.</summary>
    private static string Pooled(string connection) =>
        new NpgsqlConnectionStringBuilder(connection) { MaxPoolSize = POOL_SIZE }.ConnectionString;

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

    /// <summary>Makes a request fail that lacks a value or names an unknown kind.</summary>
    private static void Tighten(JsonSerializerOptions options)
    {
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(
            new JsonStringEnumConverter(allowIntegerValues: false)
        );
    }
}
