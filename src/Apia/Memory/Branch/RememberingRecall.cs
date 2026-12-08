using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Memory.Branch;

/// <summary>
/// What a branch gives back: its staged changes over the given stores. Every query that answers itself and every
/// stream of a vault is remembered with its answer, so the commit can ask it again; a warp answers unremembered.
/// </summary>
public sealed class RememberingRecall(IStores stores, IStagings stagings, IIdentities identities, IWarps warps)
    : IRecall
{
    // Fields count beside properties, so an answer held in a tuple or in fields compares by what it holds.
    private static readonly JsonSerializerOptions Canonical = new() { IncludeFields = true };

    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        warps
            .Results(query, Staged(), new UnscopedConditions())
            .Match(
                results => results,
                _ => Remembered(query)
            );

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        warps
            .Result(query, Staged())
            .Match(
                result => result,
                _ => Remembered(query)
            );

    public IVault<T> Vault<T>() =>
        new ValuedVault<T>(
            new TranslatableVault<T>(
                new RememberingVault<T>(
                    this,
                    Staged()
                        .Vault<T>()
                )
            )
        );

    private async IAsyncEnumerable<T> Remembered<T>(IAggregateQuery<T> query)
    {
        // Read before the query runs, so a commit landing while it runs shows as a write since.
        var commits = await Commits(stores);
        var opened = new ConcurrentBag<Type>();
        var results = await query
            .Results(
                Observed(opened)
            )
            .ToListAsync();
        stagings.Remember(
            new AskedQuestion(
                new ChangedAnswer($"{query}"),
                recall =>
                    UnorderedFingerprint(
                        query.Results(recall)
                    ),
                await UnorderedFingerprint(
                    results.ToAsyncEnumerable()
                ),
                stagings.Snapshot(),
                identities,
                warps,
                commits,
                opened
            )
        );
        foreach (var result in results)
            yield return result;
    }

    private async Task<T> Remembered<T>(IProjectionQuery<T> query)
    {
        // Read before the query runs, so a commit landing while it runs shows as a write since.
        var commits = await Commits(stores);
        var opened = new ConcurrentBag<Type>();
        var result = await query.Result(
            Observed(opened)
        );
        stagings.Remember(
            new AskedQuestion(
                new ChangedAnswer($"{query}"),
                async recall =>
                    Fingerprint(
                        await query.Result(recall)
                    ),
                Fingerprint(result),
                stagings.Snapshot(),
                identities,
                warps,
                commits,
                opened
            )
        );
        return result;
    }

    /// <summary>The branch's staged changes over the stores, as a query answering itself reads them.</summary>
    private IRecall Staged() =>
        new ComposedRecall(
            new StagedVaults(stores, stagings, identities),
            warps
        );

    /// <summary>The staged recall, recording every type opened through it.</summary>
    private IRecall Observed(IProducerConsumerCollection<Type> opened) =>
        new TypeObservingRecall(Staged(), warps, opened);

    /// <summary>
    /// The sum of the hashes of the results' canonical serialisations, modulo 2^256, which holds every result as often
    /// as it came and whatever order it came in.
    /// </summary>
    private static async Task<string> UnorderedFingerprint<T>(IAsyncEnumerable<T> results)
    {
        var sum = new byte[SHA256.HashSizeInBytes];
        await foreach (var result in results)
            Add(
                sum,
                Hashed(result)
            );
        return Convert.ToHexString(sum);
    }

    /// <summary>A hash of the result's canonical serialisation, a collection inside it counted in its order.</summary>
    private static string Fingerprint<T>(T result) =>
        Convert.ToHexString(
            Hashed(result)
        );

    private static byte[] Hashed<T>(T value) =>
        SHA256.HashData(
            JsonSerializer.SerializeToUtf8Bytes(value, Canonical)
        );

    /// <summary>Adds the addend into the sum, both read as unsigned big-endian numbers, dropping the carry out of the top byte.</summary>
    private static void Add(byte[] sum, byte[] addend)
    {
        var carry = 0;
        for (var index = sum.Length - 1; index >= 0; index--)
        {
            var total = sum[index] + addend[index] + carry;
            sum[index] = (byte)total;
            carry = total >> 8;
        }
    }

    /// <summary>Every commit record the stores hold.</summary>
    private static async Task<IReadOnlyCollection<TypeCommit>> Commits(IStores stores) => await
        stores
            .Store<TypeCommit>()
            .All()
            .ToListAsync();
}
