using System.Diagnostics;
using Comparison;
using Dapper;
using Npgsql;
using NpgsqlTypes;

// dotnet run -c Release -- CONNECTION POSTS
// Creates a database of its own on the server, measures there, and drops it.
const int AUTHORS = 1000;
const int WORKERS = 8;
const int ROUNDS = 5;
const int POSTS_PER_COMMIT = 10_000;
const int LONG_SECONDS = 900;
var roundTime = TimeSpan.FromSeconds(2);
var server = new NpgsqlConnectionStringBuilder(args[0]) { Pooling = false };
var posts = int.Parse(args[1]);
var name = $"apia_comparison_{Guid.NewGuid():N}";
var own = new NpgsqlConnectionStringBuilder(args[0]) { Database = name, MaxPoolSize = 20, MaxAutoPrepare = 32 }.ConnectionString;

await Run(server.ConnectionString, $"create database {name}");
try
{
    await using var database = NpgsqlDataSource.Create(own);
    var apia = new ApiaPosts(own);
    await Seed(database, apia);
    await Clean();
    var ways = new (string Name, IPosts Posts)[]
    {
        ("Apia", apia), ("EF Core", new EfPosts(database)), ("Dapper", new DapperPosts(database))
    };
    foreach (var way in ways)
        await Check(way.Name, way.Posts);
    await Clean();
    // The counts stand ahead of the saves, so every way counts the same posts.
    var tasks = new (string Name, Func<IPosts, Task<bool>> Work)[]
    {
        ("read a post", async way => (await way.Post(Id(Random.Shared.Next(posts)))).LikeCount >= 0),
        ("count all posts", async way => await way.Count() > 0),
        ("count the posts of an author", async way => await way.CountOf(Author(Random.Shared.Next(AUTHORS))) > 0),
        ("save a new post", way => way.Save(NewPost(Guid.NewGuid(), Random.Shared.Next(AUTHORS)))),
        ("change a post", way => way.Like(Id(Random.Shared.Next(posts))))
    };
    var rates = new Dictionary<(string, string), List<double>>();
    // The first round warms up. Each round starts with another way, and from the same posts.
    for (var round = 0; round <= ROUNDS; round++)
    {
        foreach (var task in tasks)
            for (var turn = 0; turn < ways.Length; turn++)
            {
                var way = ways[(turn + round) % ways.Length];
                var rate = await Rate(() => task.Work(way.Posts));
                if (round > 0)
                    (rates.TryGetValue((task.Name, way.Name), out var known)
                        ? known
                        : rates[(task.Name, way.Name)] = []).Add(rate);
            }
        await Clean();
    }
    Console.WriteLine($"{posts} posts, {WORKERS} requests at a time, a second, median of {ROUNDS} rounds (least-most)");
    foreach (var task in tasks)
        foreach (var way in ways)
        {
            var sorted = rates[(task.Name, way.Name)].Order().ToList();
            Console.WriteLine(
                $"{task.Name,-30}{way.Name,-9}{sorted[ROUNDS / 2],9:F0}   ({sorted[0]:F0}-{sorted[^1]:F0})"
            );
        }
}
finally
{
    NpgsqlConnection.ClearAllPools();
    await Run(server.ConnectionString, $"drop database if exists {name} with (force)");
}

Guid Id(int number) => Guid.ParseExact($"{number + 1:x32}", "N");

Guid Author(int number) => Guid.ParseExact($"{1_000_000_000L + number % AUTHORS:x32}", "N");

Post NewPost(Guid postId, int number) =>
    new(postId, Author(number), new string('a', 140), 0, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

async Task Run(string connection, string statement)
{
    await using var opened = new NpgsqlConnection(connection);
    await opened.OpenAsync();
    await opened.ExecuteAsync(statement, commandTimeout: LONG_SECONDS);
}

// The same posts for each way, with an index by author.
async Task Seed(NpgsqlDataSource database, ApiaPosts apia)
{
    foreach (var chunk in Enumerable.Range(0, posts).Chunk(POSTS_PER_COMMIT))
        await apia.SaveAll(chunk.Select(number => NewPost(Id(number), number)));
    foreach (var table in new[] { "ef_posts", "dapper_posts" })
    {
        await Run(
            own,
            $"create table {table} (post_id uuid primary key, author_id uuid not null, content text not null, "
            + "like_count int not null, created_at timestamptz not null)"
        );
        await using (var connection = await database.OpenConnectionAsync())
        await using (var copy = await connection.BeginBinaryImportAsync($"copy {table} from stdin (format binary)"))
        {
            for (var number = 0; number < posts; number++)
            {
                var post = NewPost(Id(number), number);
                await copy.StartRowAsync();
                await copy.WriteAsync(post.PostId);
                await copy.WriteAsync(post.AuthorId);
                await copy.WriteAsync(post.Content);
                await copy.WriteAsync(post.LikeCount);
                await copy.WriteAsync(post.CreatedAt, NpgsqlDbType.TimestampTz);
            }
            await copy.CompleteAsync();
        }
        await Run(own, $"create index on {table} (author_id)");
    }
}

// Removes the posts that a round saved: their ids are random, and those of the seed begin with zeros.
async Task Clean()
{
    foreach (var posted in new[] { "apia.mt_doc_post_7f3f0552 where id", "ef_posts where post_id", "dapper_posts where post_id" })
        await Run(own, $"delete from {posted} > '00000001-0000-0000-0000-000000000000'");
    await Run(own, "vacuum (analyze, parallel 0)");
}

// Every way answers the same, and lets one of two changes at once win.
async Task Check(string way, IPosts checkedPosts)
{
    var likes = (await checkedPosts.Post(Id(6))).LikeCount;
    var won = 0;
    for (var round = 0; round < 50; round++)
        won += (await Task.WhenAll(Enumerable.Range(0, WORKERS).Select(_ => checkedPosts.Like(Id(6))))).Count(each => each);
    var saved = NewPost(Guid.NewGuid(), 7);
    var holds =
        await checkedPosts.Post(Id(5)) == NewPost(Id(5), 5)
        && await checkedPosts.Count() == posts
        && await checkedPosts.CountOf(Author(6)) == posts / AUTHORS
        && (await checkedPosts.Post(Id(6))).LikeCount == likes + won
        && won < 50 * WORKERS
        && await checkedPosts.Save(saved)
        && await checkedPosts.Post(saved.PostId) == saved;
    Console.WriteLine(
        $"{way}: {(holds ? "answers right, no change lost" : "ANSWERS WRONG")}, {won} of {50 * WORKERS} changes won"
    );
    if (!holds)
        throw new InvalidOperationException($"{way} answers wrong");
}

async Task<double> Rate(Func<Task<bool>> work)
{
    var done = 0;
    var watch = Stopwatch.StartNew();
    await Task.WhenAll(
        Enumerable.Range(0, WORKERS).Select(_ =>
            Task.Run(async () =>
            {
                while (watch.Elapsed < roundTime)
                    if (await work())
                        Interlocked.Increment(ref done);
            })
        )
    );
    return done / watch.Elapsed.TotalSeconds;
}
