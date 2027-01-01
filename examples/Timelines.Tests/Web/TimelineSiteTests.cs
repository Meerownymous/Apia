using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Ram;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Timelines.Memory;
using Timelines.Tests.Memory;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Timelines.Web;
using Timelines.Web.Visitors;
using Xunit;

namespace Timelines.Tests.Web;

public sealed class TimelineSiteTests
{
    [Fact]
    public async Task Open_ServesThePage()
    {
        var site = new TimelineSite(
            new DeterminismVerifyingMemory(new RamMemory(new TimelineBlueprint())),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            "http://127.0.0.1:0"
        );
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
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsJsonAsync(
            $"/people/ada/timelines/{timelineId}/posts",
            new { kind = "Link", text = "https://example.org/book" }
        );
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timelineId}/posts");
        await site.Close();

        Assert.Equal(
            ["https://example.org/book"],
            posts.EnumerateArray()
                .Select(p =>
                    p.GetProperty("post")
                        .GetProperty("text")
                        .GetString()
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_ListsOnlyTheIdAndTheTitleOfATimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var timelines = await client.GetStringAsync("/people/ada/timelines");
        await site.Close();

        Assert.Equal(
            $$"""[{"timelineId":"{{timelineId}}","title":"Travel"}]""",
            timelines
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_ListsPostsWithoutOwnerAndBlobIds(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingImagePost(
                postId,
                Guid.NewGuid(),
                "Vienna",
                new BelongingTags("coffee")
            )
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var posts = await client.GetStringAsync($"/people/ada/timelines/{timelineId}/posts");
        await site.Close();

        Assert.Equal(
            $$"""[{"post":{"postId":"{{postId}}","timelineId":"{{timelineId}}","kind":"Image","text":"Vienna","postedAt":"2026-01-01T12:01:00Z"},"labels":["coffee"]}]""",
            posts
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_FindsPostsWithoutOwnerAndBlobIds(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingImagePost(
                postId,
                Guid.NewGuid(),
                "Vienna",
                new BelongingTags("coffee")
            )
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var posts = await client.GetStringAsync("/people/ada/posts?label=coffee");
        await site.Close();

        Assert.Equal(
            $$"""[{"post":{"postId":"{{postId}}","timelineId":"{{timelineId}}","kind":"Image","text":"Vienna","postedAt":"2026-01-01T12:01:00Z"},"labels":["coffee"]}]""",
            posts
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNoValue_WhenAPostIsTagged(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingImagePost(
                postId,
                Guid.NewGuid(),
                "Vienna",
                new BelongingTags("coffee")
            )
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var tagging = await client.PostAsJsonAsync($"/people/ada/posts/{postId}/tags", new { label = "vienna" });
        await site.Close();

        Assert.Equal(
            HttpStatusCode.NoContent,
            tagging.StatusCode
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNoValue_WhenATextIsPosted(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var posting = await client.PostAsJsonAsync(
            $"/people/ada/timelines/{timelineId}/posts",
            new { kind = "Text", text = "Café Central" }
        );
        await site.Close();

        Assert.Equal(HttpStatusCode.NoContent, posting.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNoValue_WhenAnImageIsPosted(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var posting = await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/images?caption=Vienna",
            new ByteArrayContent([1, 2, 3]) { Headers = { ContentType = new("image/png") } }
        );
        await site.Close();

        Assert.Equal(HttpStatusCode.NoContent, posting.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNoValue_WhenAVideoIsPosted(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var posting = await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/videos?caption=Vienna",
            new ByteArrayContent([1, 2, 3]) { Headers = { ContentType = new("video/mp4") } }
        );
        await site.Close();

        Assert.Equal(HttpStatusCode.NoContent, posting.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNoValue_WhenAnImageIsPostedAgain(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingImagePost(postId, Guid.NewGuid(), "Vienna")
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var reposting = await client.PostAsJsonAsync($"/people/ada/posts/{postId}/reposts", new { timelineId, caption = "Again" });
        await site.Close();

        Assert.Equal(HttpStatusCode.NoContent, reposting.StatusCode);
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
        ).Plant(memory);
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
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            Guid.NewGuid(),
            new BelongingPost(postId, "Café Central")
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsJsonAsync($"/people/ada/posts/{postId}/tags", new { label = "coffee" });
        var tagged = await client.GetFromJsonAsync<JsonElement>("/people/ada/posts?label=coffee");
        await site.Close();

        Assert.Equal(
            ["Café Central"],
            tagged.EnumerateArray()
                .Select(p =>
                    p.GetProperty("post")
                        .GetProperty("text")
                        .GetString()
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_TagsANewPost_ByTheIdInItsTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsJsonAsync(
            $"/people/ada/timelines/{timelineId}/posts",
            new { kind = "Text", text = "Café Central" }
        );
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timelineId}/posts");
        await client.PostAsJsonAsync(
            $"/people/ada/posts/{posts[0].GetProperty("post").GetProperty("postId").GetGuid()}/tags",
            new { label = "coffee" }
        );
        var tagged = await client.GetFromJsonAsync<JsonElement>("/people/ada/posts?label=coffee");
        await site.Close();

        Assert.Equal(
            ["Café Central"],
            tagged.EnumerateArray()
                .Select(p =>
                    p.GetProperty("post")
                        .GetProperty("text")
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
        ).Plant(memory);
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
    public async Task Open_ServesThePictureOfAPostedImage(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var raw = Enumerable.Range(0, 100_000)
            .Select(index => (byte)(index % 251))
            .ToArray();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/images?caption=Vienna",
            new ByteArrayContent(raw) { Headers = { ContentType = new("image/png") } }
        );
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timelineId}/posts");
        var picture = await client.GetByteArrayAsync($"/people/ada/posts/{posts[0].GetProperty("post").GetProperty("postId").GetGuid()}/image");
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
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/images?caption=Vienna",
            new ByteArrayContent([1, 2, 3]) { Headers = { ContentType = new("image/png") } }
        );
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timelineId}/posts");
        var response = await client.GetAsync($"/people/ada/posts/{posts[0].GetProperty("post").GetProperty("postId").GetGuid()}/image");
        await site.Close();

        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_RefusesAnImageThatIsNoImage(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/images?caption=Ticket",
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
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        var ada = new Visitor("ada");
        await new Scenario(
            new JpegImage(
                imageId,
                new VisitorIdentity()
                    .Of(ada),
                1,
                2,
                3
            ),
            new TravelTimeline(
                ada,
                Guid.NewGuid(),
                new BelongingImagePost(postId, imageId, "Vienna")
            )
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.GetAsync($"/people/bob/posts/{postId}/image");
        await site.Close();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_ServesTheFootageOfAPostedVideo(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var raw = Enumerable.Range(0, 100_000)
            .Select(index => (byte)(index % 251))
            .ToArray();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/videos?caption=Vienna",
            new ByteArrayContent(raw) { Headers = { ContentType = new("video/mp4") } }
        );
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timelineId}/posts");
        var footage = await client.GetByteArrayAsync($"/people/ada/posts/{posts[0].GetProperty("post").GetProperty("postId").GetGuid()}/video");
        await site.Close();

        Assert.Equal(raw, footage);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_ServesTheRangeOfTheFootageAsked(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var raw = Enumerable.Range(0, 200_000)
            .Select(index => (byte)(index % 251))
            .ToArray();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/videos?caption=Vienna",
            new ByteArrayContent(raw) { Headers = { ContentType = new("video/mp4") } }
        );
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timelineId}/posts");
        var response = await client.SendAsync(
            new HttpRequestMessage(
                HttpMethod.Get,
                $"/people/ada/posts/{posts[0].GetProperty("post").GetProperty("postId").GetGuid()}/video"
            )
            {
                Headers = { Range = new(70_000, 79_999) }
            }
        );
        var footage = await response.Content.ReadAsByteArrayAsync();
        await site.Close();

        Assert.Equal(raw[70_000..80_000], footage);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_ServesTheFootageInItsMediaType(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/videos?caption=Vienna",
            new ByteArrayContent([1, 2, 3]) { Headers = { ContentType = new("video/webm") } }
        );
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timelineId}/posts");
        var response = await client.GetAsync($"/people/ada/posts/{posts[0].GetProperty("post").GetProperty("postId").GetGuid()}/video");
        await site.Close();

        Assert.Equal("video/webm", response.Content.Headers.ContentType?.MediaType);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_StreamsAVideoBeyondTheLimitOfARequestBody(IFreshMemories memories)
    {
        const int MEBIBYTE_BYTES = 1024 * 1024;
        const int LONG_VIDEO_BYTES = 40 * MEBIBYTE_BYTES;
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        var raw = RandomNumberGenerator.GetBytes(LONG_VIDEO_BYTES);
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address(), Timeout = TimeSpan.FromMinutes(5) };
        await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/videos?caption=Long",
            new ByteArrayContent(raw) { Headers = { ContentType = new("video/mp4") } }
        );
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{timelineId}/posts");
        var footage = await client.GetByteArrayAsync($"/people/ada/posts/{posts[0].GetProperty("post").GetProperty("postId").GetGuid()}/video");
        await site.Close();

        Assert.Equal(raw, footage);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_RefusesAVideoThatIsNoVideo(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsync(
            $"/people/ada/timelines/{timelineId}/videos?caption=Ticket",
            new ByteArrayContent([1, 2, 3]) { Headers = { ContentType = new("image/png") } }
        );
        await site.Close();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNotFoundForAnotherVisitorsFootage(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        var ada = new Visitor("ada");
        await new Scenario(
            new Mp4Video(
                videoId,
                new VisitorIdentity()
                    .Of(ada),
                1,
                2,
                3
            ),
            new TravelTimeline(
                ada,
                Guid.NewGuid(),
                new BelongingVideoPost(postId, videoId, "Vienna")
            )
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.GetAsync($"/people/bob/posts/{postId}/video");
        await site.Close();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_ShowsAnImageInASecondTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travelId = Guid.NewGuid();
        var readingId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        var ada = new Visitor("ada");
        await new Scenario(
            new JpegImage(
                imageId,
                new VisitorIdentity()
                    .Of(ada),
                1,
                2,
                3
            ),
            new TravelTimeline(
                ada,
                travelId,
                new BelongingImagePost(postId, imageId, "Vienna")
            ),
            new TravelTimeline(ada, readingId)
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        await client.PostAsJsonAsync($"/people/ada/posts/{postId}/reposts", new { timelineId = readingId, caption = "Again" });
        var posts = await client.GetFromJsonAsync<JsonElement>($"/people/ada/timelines/{readingId}/posts");
        await client.DeleteAsync($"/people/ada/timelines/{travelId}");
        var kept = await client.GetByteArrayAsync($"/people/ada/posts/{posts[0].GetProperty("post").GetProperty("postId").GetGuid()}/image");
        await site.Close();

        Assert.Equal(new byte[] { 1, 2, 3 }, kept);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNotFoundForARepostOfAnotherVisitorsPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travelId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        var imageId = Guid.NewGuid();
        var ada = new Visitor("ada");
        await new Scenario(
            new JpegImage(
                imageId,
                new VisitorIdentity()
                    .Of(ada),
                1,
                2,
                3
            ),
            new TravelTimeline(
                ada,
                travelId,
                new BelongingImagePost(postId, imageId, "Vienna")
            )
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsJsonAsync($"/people/bob/posts/{postId}/reposts", new { timelineId = travelId, caption = "Mine" });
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
        ).Plant(memory);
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
        ).Plant(memory);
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
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingPost(Guid.NewGuid(), "Vienna")
        ).Plant(memory);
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
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingPost(Guid.NewGuid(), "Vienna")
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsJsonAsync(
            $"/people/bob/timelines/{timelineId}/posts",
            new { kind = "Text", text = "mine now" }
        );
        await site.Close();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Open_AnswersNotFoundForAnImageIntoAnotherVisitorsTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingPost(Guid.NewGuid(), "Vienna")
        ).Plant(memory);
        var site = new TimelineSite(memory, () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "http://127.0.0.1:0");
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.PostAsync(
            $"/people/bob/timelines/{timelineId}/images?caption=Vienna",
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
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            Guid.NewGuid(),
            new BelongingPost(postId, "Vienna")
        ).Plant(memory);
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
            new PlantableEntity<Tag>(
                new Tag(
                    Guid.NewGuid(),
                    postId,
                    new VisitorIdentity()
                        .Of(new Visitor("bob")),
                    "mine"
                )
            )
        ).Plant(memory);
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
        var postId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            Guid.NewGuid(),
            new BelongingPost(postId, "Vienna")
        ).Plant(memory);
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
        var site = new TimelineSite(
            new DeterminismVerifyingMemory(new RamMemory(new TimelineBlueprint())),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            "http://127.0.0.1:0"
        );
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
        var site = new TimelineSite(
            new DeterminismVerifyingMemory(new RamMemory(new TimelineBlueprint())),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            "http://127.0.0.1:0"
        );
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
        var memory = new DeterminismVerifyingMemory(new RamMemory(new TimelineBlueprint()));
        var timelineId = Guid.NewGuid();
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId
        ).Plant(memory);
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
    [Theory]
    [InlineData("POST", "posts/22222222-2222-2222-2222-222222222222/tags", "application/json", "{\"label\":\"vienna\"}", "The post changed in the meantime. Try again.")]
    [InlineData("POST", "posts/22222222-2222-2222-2222-222222222222/reposts", "application/json", "{\"timelineId\":\"11111111-1111-1111-1111-111111111111\",\"caption\":\"Again\"}", "The post or the timeline changed in the meantime. Try again.")]
    [InlineData("DELETE", "posts/22222222-2222-2222-2222-222222222222", "application/json", "", "The post or its images and videos changed in the meantime. Try again.")]
    [InlineData("POST", "timelines/11111111-1111-1111-1111-111111111111/posts", "application/json", "{\"kind\":\"Text\",\"text\":\"Vienna\"}", "The timeline changed in the meantime. Try again.")]
    [InlineData("POST", "timelines/11111111-1111-1111-1111-111111111111/images?caption=Vienna", "image/png", "raw", "The timeline changed in the meantime. Try again.")]
    [InlineData("POST", "timelines/11111111-1111-1111-1111-111111111111/videos?caption=Vienna", "video/mp4", "raw", "The timeline changed in the meantime. Try again.")]
    [InlineData("DELETE", "timelines/11111111-1111-1111-1111-111111111111", "application/json", "", "The timeline or its posts changed in the meantime. Try again.")]
    public async Task Open_SaysWhatChangedMeanwhile(string method, string path, string mediaType, string body, string reason)
    {
        var memory = new DeterminismVerifyingMemory(new RamMemory(new TimelineBlueprint()));
        var timelineId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var postId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        await new TravelTimeline(
            new Visitor("ada"),
            timelineId,
            new BelongingImagePost(postId, Guid.NewGuid(), "Vienna")
        ).Plant(memory);
        var site = new TimelineSite(
            new AsMemory(
                memory.Recall(),
                new CommitDelayingMemorizing(
                    memory.Memorizing(),
                    () =>
                        AssertMemory.Commits(() =>
                            memory.Commit(async branch =>
                            {
                                await branch.Delete<Post>(postId);
                                await branch.Delete<Timeline>(timelineId);
                            })
                        )
                )
            ),
            () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            "http://127.0.0.1:0"
        );
        await site.Open();
        using var client = new HttpClient { BaseAddress = site.Address() };
        var response = await client.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), $"/people/ada/{path}")
            {
                Content = new ByteArrayContent(
                    Encoding.UTF8.GetBytes(body)
                )
                {
                    Headers = { ContentType = new(mediaType) }
                }
            }
        );
        var answer = await response.Content.ReadAsStringAsync();
        await site.Close();

        Assert.Equal(
            (HttpStatusCode.Conflict, $"{{\"reason\":\"{reason}\"}}"),
            (response.StatusCode, answer)
        );
    }
}
