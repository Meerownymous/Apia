using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Apia.Identity;
using Timelines.Backend;
using Timelines.Entities;
using Timelines.Tests.Backend;
using Timelines.Tests.Given;
using Timelines.Web.Visitors;
using Xunit;

namespace Timelines.Tests.Web;

public sealed class TimelineSiteTests
{
    [Fact]
    public async Task Open_ServesThePage()
    {
        var site = await new GivenSite(new RamTimelineMemory()).Result();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var page = await client.GetStringAsync("/");
        await site.Close();

        Assert.Contains("<title>Timelines</title>", page);
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Open_CreatesATimelineForTheVisitor(IFreshMemories memories)
    {
        var site = await new GivenSite(memories.Memory()).Result();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsJsonAsync("/people/ada/timelines", new { title = "Travel" });
        var timelines = await client.GetFromJsonAsync<JsonElement>("/people/ada/timelines");
        await site.Close();

        Assert.Equal(["Travel"], timelines.EnumerateArray().Select(t => t.GetProperty("title").GetString()));
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Open_KeepsTimelinesFromOtherVisitors(IFreshMemories memories)
    {
        var site = await new GivenSite(memories.Memory()).Result();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsJsonAsync("/people/ada/timelines", new { title = "Travel" });
        var timelines = await client.GetFromJsonAsync<JsonElement>("/people/bob/timelines");
        await site.Close();

        Assert.Empty(timelines.EnumerateArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Open_PostsIntoATimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(
            memory, new OwnerIdOfVisitor().Of(new Visitor("ada")), "Reading"
        ).Result();
        var site = await new GivenSite(memory).Result();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsJsonAsync(
            $"/people/ada/timelines/{timeline.TimelineId}/posts",
            new { kind = "Link", content = "https://example.org/book" }
        );
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timeline.TimelineId}/posts");
        await site.Close();

        Assert.Equal(
            ["https://example.org/book"],
            posts.EnumerateArray().Select(p => p.GetProperty("post").GetProperty("content").GetString())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Open_SendsTheMomentOfAPostInUtc(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(
            memory, new OwnerIdOfVisitor().Of(new Visitor("ada")), "Travel"
        ).Result();
        await new GivenPost(memory, new StepClock(), timeline, PostKind.Place, "Café Central").Result();
        var site = await new GivenSite(memory).Result();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timeline.TimelineId}/posts");
        await site.Close();

        Assert.Equal("2026-01-01T12:01:00Z", posts[0].GetProperty("post").GetProperty("postedAt").GetString());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Open_FindsAPostByTheLabelItWasGiven(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(
            memory, new OwnerIdOfVisitor().Of(new Visitor("ada")), "Travel"
        ).Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Place, "Café Central").Result();
        var site = await new GivenSite(memory).Result();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsJsonAsync($"/people/ada/posts/{post.PostId}/tags", new { label = "coffee" });
        var found = await client.GetFromJsonAsync<JsonElement>("/people/ada/posts?label=coffee");
        await site.Close();

        Assert.Equal(
            ["Café Central"],
            found.EnumerateArray().Select(p => p.GetProperty("post").GetProperty("content").GetString())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Open_DeletesAPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(
            memory, new OwnerIdOfVisitor().Of(new Visitor("ada")), "Travel"
        ).Result();
        var post = await new GivenPost(memory, new StepClock(), timeline, PostKind.Text, "Gone").Result();
        var site = await new GivenSite(memory).Result();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.DeleteAsync($"/people/ada/posts/{post.PostId}");
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timeline.TimelineId}/posts");
        await site.Close();

        Assert.Empty(posts.EnumerateArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Open_DeletesATimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(
            memory, new OwnerIdOfVisitor().Of(new Visitor("ada")), "Travel"
        ).Result();
        var site = await new GivenSite(memory).Result();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.DeleteAsync($"/people/ada/timelines/{timeline.TimelineId}");
        var timelines = await client.GetFromJsonAsync<JsonElement>("/people/ada/timelines");
        await site.Close();

        Assert.Empty(timelines.EnumerateArray());
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Open_AnswersNotFoundForAnotherVisitorsTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(
            memory, new OwnerIdOfVisitor().Of(new Visitor("ada")), "Travel"
        ).Result();
        var site = await new GivenSite(memory).Result();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.DeleteAsync($"/people/bob/timelines/{timeline.TimelineId}");
        await site.Close();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Open_SaysWhyARequestIsUnacceptable()
    {
        var site = await new GivenSite(new RamTimelineMemory()).Result();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsJsonAsync("/people/ada/timelines", new { title = " " });
        await site.Close();

        Assert.Equal(
            "A timeline needs a title.",
            (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("reason").GetString()
        );
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"title\":null}")]
    [InlineData("null")]
    public async Task Open_RefusesATimelineWithoutATitle(string body)
    {
        var site = await new GivenSite(new RamTimelineMemory()).Result();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsync(
            "/people/ada/timelines", new StringContent(body, Encoding.UTF8, "application/json")
        );
        await site.Close();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("7")]
    [InlineData("\"Song\"")]
    public async Task Open_RefusesAnUnknownKindOfPost(string kind)
    {
        var memory = new RamTimelineMemory();
        var timeline = await new GivenTimeline(
            memory, new OwnerIdOfVisitor().Of(new Visitor("ada")), "Travel"
        ).Result();
        var site = await new GivenSite(memory).Result();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsync(
            $"/people/ada/timelines/{timeline.TimelineId}/posts",
            new StringContent($"{{\"kind\":{kind},\"content\":\"x\"}}", Encoding.UTF8, "application/json")
        );
        await site.Close();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
