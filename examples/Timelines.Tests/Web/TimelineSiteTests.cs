using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Apia.Test.Shared.Seeding;
using Xunit;
using Timelines.UseCases.Tags;
using Timelines.Backend;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.Web;
using Timelines.Web.Visitors;

namespace Timelines.Tests.Web;

public sealed class TimelineSiteTests
{
    [Fact]
    public async Task Open_ServesThePage()
    {
        var site = new TimelineSite(new RamTimelineMemory(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var page = await client.GetStringAsync("/");
        await site.Close();

        Assert.Contains("<title>Timelines</title>", page);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_CreatesATimelineForTheVisitor(IFreshMemories memories)
    {
        var site = new TimelineSite(memories.Memory(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsJsonAsync("/people/ada/timelines", new { title = "Travel" });
        var timelines = await client.GetFromJsonAsync<JsonElement>("/people/ada/timelines");
        await site.Close();

        Assert.Equal(
            ["Travel"],
            timelines.EnumerateArray()
                .Select(t =>
                    t.GetProperty("title")
                        .GetString()
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_KeepsTimelinesFromOtherVisitors(IFreshMemories memories)
    {
        var site = new TimelineSite(memories.Memory(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsJsonAsync("/people/ada/timelines", new { title = "Travel" });
        var timelines = await client.GetFromJsonAsync<JsonElement>("/people/bob/timelines");
        await site.Close();

        Assert.Empty(timelines.EnumerateArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_PostsIntoATimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsJsonAsync(
            $"/people/ada/timelines/{timelineId}/posts",
            new { kind = "Link", content = "https://example.org/book" }
        );
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timelineId}/posts");
        await site.Close();

        Assert.Equal(
            ["https://example.org/book"],
            posts.EnumerateArray()
                .Select(p =>
                    p.GetProperty("post")
                        .GetProperty("content")
                        .GetString()
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_SendsTheMomentOfAPostInUtc(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingPost(
                new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                "Café Central"
            )
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timelineId}/posts");
        await site.Close();

        Assert.Equal(
            "2026-01-01T12:01:00Z",
            posts[0].GetProperty("post")
                .GetProperty("postedAt")
                .GetString()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_FindsAPostByTheLabelItWasGiven(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingPost(postId, "Café Central")
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsJsonAsync($"/people/ada/posts/{postId}/tags", new { label = "coffee" });
        var posts = await client.GetFromJsonAsync<JsonElement>("/people/ada/posts?label=coffee");
        await site.Close();

        Assert.Equal(
            ["Café Central"],
            posts.EnumerateArray()
                .Select(p =>
                    p.GetProperty("post")
                        .GetProperty("content")
                        .GetString()
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_DeletesAPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingPost(postId, "Gone")
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.DeleteAsync($"/people/ada/posts/{postId}");
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timelineId}/posts");
        await site.Close();

        Assert.Empty(posts.EnumerateArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_ServesThePictureOfAPostedPhoto(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var raw = Enumerable.Range(0, 100_000)
            .Select(index => (byte)(index % 251))
            .ToArray();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var posting = await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/photos?caption=Vienna",
            new ByteArrayContent(raw) { Headers = { ContentType = new("image/png") } }
        );
        var post = await posting.Content.ReadFromJsonAsync<JsonElement>();
        var picture = await client.GetByteArrayAsync(
            $"/people/ada/posts/{post.GetProperty("postId").GetGuid()}/photo"
        );
        await site.Close();

        Assert.Equal(raw, picture);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_ServesThePictureInItsMediaType(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var posting = await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/photos?caption=Vienna",
            new ByteArrayContent([1, 2, 3]) { Headers = { ContentType = new("image/png") } }
        );
        var post = await posting.Content.ReadFromJsonAsync<JsonElement>();
        var response = await client.GetAsync(
            $"/people/ada/posts/{post.GetProperty("postId").GetGuid()}/photo"
        );
        await site.Close();

        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_RefusesAPhotoThatIsNoImage(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/photos?caption=Ticket",
            new ByteArrayContent([1, 2, 3]) { Headers = { ContentType = new("application/pdf") } }
        );
        await site.Close();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNotFoundForAnotherVisitorsPicture(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingPost(
                postId,
                "Vienna",
                new BelongingPhoto(1, 2, 3)
            )
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.GetAsync($"/people/bob/posts/{postId}/photo");
        await site.Close();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_DeletesATimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.DeleteAsync($"/people/ada/timelines/{timelineId}");
        var timelines = await client.GetFromJsonAsync<JsonElement>("/people/ada/timelines");
        await site.Close();

        Assert.Empty(timelines.EnumerateArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNotFoundForAnotherVisitorsTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.DeleteAsync($"/people/bob/timelines/{timelineId}");
        await site.Close();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNotFoundForThePostsOfAnotherVisitorsTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingPost(postId, "Vienna")
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.GetAsync($"/people/bob/timelines/{timelineId}/posts");
        await site.Close();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNotFoundForAPostIntoAnotherVisitorsTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingPost(postId, "Vienna")
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsJsonAsync(
            $"/people/bob/timelines/{timelineId}/posts",
            new { kind = "Text", content = "mine now" }
        );
        await site.Close();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNotFoundForAPhotoIntoAnotherVisitorsTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingPost(postId, "Vienna")
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsync(
            $"/people/bob/timelines/{timelineId}/photos?caption=Vienna",
            new ByteArrayContent([1, 2, 3]) { Headers = { ContentType = new("image/png") } }
        );
        await site.Close();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNotFoundForATagOnAnotherVisitorsPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingPost(postId, "Vienna")
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsJsonAsync($"/people/bob/posts/{postId}/tags", new { label = "mine" });
        await site.Close();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_FindsNoPostOfAnotherVisitor_ByTheLabelTheVisitorGave(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new Scenario(
            new TravelTimeline(
                new Visitor("ada"),
                Guid.NewGuid(),
                new BelongingPost(postId, "Vienna")
            ),
            new Seed<Tag>(
                new Tag(
                    Guid.NewGuid(),
                    postId,
                    new VisitorIdentity()
                        .Of(
                            new Visitor("bob")
                        ),
                    "mine"
                )
            )
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var posts = await client.GetFromJsonAsync<JsonElement>("/people/bob/posts?label=mine");
        await site.Close();

        Assert.Empty(posts.EnumerateArray());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNotFoundForTheDeletionOfAnotherVisitorsPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingPost(postId, "Vienna")
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.DeleteAsync($"/people/bob/posts/{postId}");
        await site.Close();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Open_SaysWhyARequestIsUnacceptable()
    {
        var site = new TimelineSite(new RamTimelineMemory(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsJsonAsync("/people/ada/timelines", new { title = " " });
        await site.Close();

        Assert.Equal(
            "A timeline needs a title.",
            (await response.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("reason")
                .GetString()
        );
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"title\":null}")]
    [InlineData("null")]
    public async Task Open_RefusesATimelineWithoutATitle(string body)
    {
        var site = new TimelineSite(new RamTimelineMemory(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsync(
            "/people/ada/timelines",
            new StringContent(body, Encoding.UTF8, "application/json")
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
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        )
            .Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/posts",
            new StringContent($"{{\"kind\":{kind},\"content\":\"x\"}}", Encoding.UTF8, "application/json")
        );
        await site.Close();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
