# Working with Apia

A use case reads and writes entities through a memory. You compose the memory once: in RAM, on files or on Postgres.

## Before you write what a use case takes or returns

A wish and an outcome never contain an entity, a record inside one or its id type, so pack their values into new
records. Otherwise the stored model shapes the API and its clients, and data gets out that nobody needs.

| You write | It contains |
| --- | --- |
| `Wish`, nested in the use case | Only what the use case needs |
| The outcome, nested in the same use case | Only values whose reader you can name. An enum may pass |
| `Done`, if the caller needs no value: `PostLiking` | Nothing |
| A record that is only a part of one of these, nested inside it | The same as the record around it |
| A single value, such as a count: `UseCaseEnvelope<LikesByPost.Wish, int>` | The value as it is |
| A refusal, in a file of its own beside the use cases: `NoSuchPost` | What was refused |

This use case has a wish, an outcome and a part of that outcome:

```csharp
public sealed class ChangesByPost(IRecall recall)
    : UseCaseEnvelope<
        ChangesByPost.Wish,
        ChangesByPost.History
    >(async wish => …)
{
    public sealed record Wish(Guid PostId);

    public sealed record History(IReadOnlyList<History.Change> Changes)
    {
        public sealed record Change(string Text, DateTime ChangedAt);
    }
}
```

## Write a use case with Eluvion

If a use case has many steps, write it as a chain with [Eluvion](https://github.com/Meerownymous/Eluvion). Add the
package `Apia.Eluvion`, which brings Eluvion along:

```csharp
public sealed class PostTagging(IMemorizing memorizing)
    : UseCaseEnvelope<
        PostTagging.Wish,
        OneOf<Done, NoSuch<Guid>, Conflict>
    >(seed =>
    {
        var branch = memorizing.NewBranch();
        return seed
            .VerifiedAgainst(new UnknownPost(branch))
            .Craft(new WishAsTag())
            .Effect(new InBranch<Tag>(branch))
            .CraftOrElse(
                new CommittedBranch(
                    branch,
                    new Conflict("The post changed in the meantime.")
                ),
                (_, conflict) => conflict
            );
    })
{
    public sealed record Wish(Guid PostId, string Label);
}
```

| You need | Write |
| --- | --- |
| A branch | Open it inside the chain, so that each run has its own |
| A refusal | One of `Replycate`: `NoSuch`, `Incomplete`, `Unacceptable`, `Forbidden` or `Conflict`, without a record of your own |
| A check before the chain | `.VerifiedAgainst(…)` with a step for each refusal |
| To save or delete | `new InBranch<Tag>(branch)` or `new DeletionsInBranch<Tag>(branch)` |
| To commit | `.Craft(new CommittedBranch(branch, new Conflict("…")))` as the last step, which answers `Done`. The text contains nothing stored. The value before it is a class, because a struct doesn't compile there |
| To commit, with a value for the caller | `new CommittedBranch<Created>(branch, new Conflict("…"))` |
| To commit beside other refusals | `CraftOrElse`, as above |
| To run the use case again on a `Conflict` | `.RetriedOn(new Any<Conflict>(), attempts: 2)` as the last call, with `using Eluvion.Fact;`. Not for a wish with a stream, because the second run finds it empty |
| To check that the storage answers | `new AnswerInTime<Tag>(memory.Recall(), TimeSpan.FromSeconds(3), TimeProvider.System)`, which throws the reason if it does not |
| To run it | `.Yield(wish)` |

`IUseCase` and `UseCaseEnvelope` come from Eluvion, so delete your own once every use case is a chain.

The wish and the outcome follow the rules above. The package `Eluvion.Snippers.Harsh` checks them in the build if
`.editorconfig` names your entities:

```ini
[*.cs]
eluvion.stored_namespaces = Shop.UseCases
eluvion.stored_types = Stale
```

Two examples show whole use cases:

| Example | Shows |
| --- | --- |
| [Timelines.Eluvion](https://github.com/Meerownymous/Apia/tree/main/examples/Timelines.Eluvion) | Writing, deleting, reading and images, each in one person's memory |
| [SocialNetwork.Eluvion](https://github.com/Meerownymous/Apia/tree/main/examples/SocialNetwork.Eluvion) | Members, follows and likes, with a `Conflict` for what is there already |

## Before you add a member to an entity

Ask: may many people change it at once? If so, all but one of the overlapping commits are `Stale`, and
APIA7001_AccumulatingMember warns you.

| You have | Model it as |
| --- | --- |
| A count, such as likes or views | One entity for each event, and a `CountQuery` over them |
| A limited supply, such as a stock or seats | One entity for each unit |
| A value that one person changes | A member of the entity; suppress APIA7001_AccumulatingMember there and say why |

## Before you finish a use case that writes

Write a test in which two wishes overlap, and count what is stored. In this example, Bob's whole like runs after the
other like has done its reads and before it commits:

```csharp
new CommitDelayingMemorizing(
    memory.Memorizing(),
    () => new PostLiking(memory.Memorizing()).Run(new(bobId, postId))
)
```

## Read the outcome of a commit

If a commit is `Stale`, it has written nothing. APIA7002_UnreadCommit warns you if nothing reads the outcome of a commit.

| You want | Write |
| --- | --- |
| A refusal, `Conflict` of Replycate, whose text says what happened and contains nothing stored. `Stale` stays inside the use case, because it names entities with their ids | `await branch.Commit() is { Value: Stale } ? new Conflict("The post changed in the meantime.") : new Done()` |
| Another answer | `await branch.CommitOr(answer)` or `await memory.CommitOr(async branch => …, answer)` |
| A test that fails if the commit is `Stale` | `await AssertBranch.Commits(() => branch.Commit())` |

An outcome you expect and can't settle is a value in the return type, up to the edge of the app, where you answer it. An
exception only reports what the caller can't expect, such as a lost connection.

## Match on an answer still on its way

If you have to name the result type, name every type argument:

```csharp
await branch.Recall()
    .Entities<Post>()
    .Entity(postId)
    .Match<Post, NoSuch<Guid>, OneOf<PostText, NoSuchPost>>(
        post => new PostText(post.Content),
        _ => new NoSuchPost(postId)
    );
```

## Namespaces

| Namespace | Contains |
| --- | --- |
| `Apia` | `memory.CommitOr(…)`, `entities.EntityOr(…)`, `memory.NewBranch()`, and `Match` on an answer still on its way |
| `Apia.Memory` | `IMemory`, `IRecall`, and `SilentMemory` for a test, whose reads and commits never end |
| `Apia.Memory.Branch` | `IMemorizing`, `IBranch`, `CommitDelayingMemorizing` |
| `Apia.Memory.Branch.Commit` | `Committed`, `Stale` |
| `Apia.Memory.Blueprint` | `EntityBlueprint`, `BlueprintEnvelope` |
| `Apia.Indexes` | `EntityIndexes` |
| `Apia.Query` | `CountQuery`, `ProjectionQueryEnvelope`, `AggregateQueryEnvelope` |
| `Replycate`, a package that Apia brings along | `Done`, and the refusals `NoSuch`, `Incomplete`, `Unacceptable`, `Forbidden` and `Conflict`, each with a text or a value: `NoSuch<Guid>` |
| `Apia.Ram`, `Apia.File`, `Apia.Postgres` | `RamMemory`, `FileMemory`, `PostgresMemory` |
