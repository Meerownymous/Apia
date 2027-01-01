---
status: accepted
---

# The refusals come from Replycate

Amends [ADR-0097](0097-an-expected-outcome-is-a-value.md),
[ADR-0098](0098-steps-of-eluvion-over-a-branch.md).

## Decision

Apia answers with the refusals of [Replycate](https://github.com/Meerownymous/Replycate), which needs no other package:

| Answer | Until now | It says |
| --- | --- | --- |
| `NoSuch<Guid>` | `NotFound` | no entity has this id |
| `Incomplete<Guid>` | `IncompleteBlob` | the blob with this id still lacks a piece |

`CommittedBranch` of `Apia.Eluvion` answers with the `Conflict` of Replycate.

## Why

Apia, Eluvion and AspDeck need the same answers. With one package, a use case can pass on what a read answers, and
AspDeck knows its HTTP status.

## Consequences

- An app uses these refusals with or without Eluvion, and declares one of its own only if none fits.
- `Content()` gives the id as an `object`. Code that needs a `Guid` keeps the one it asked with.
- `OneOf.Types.NotFound` no longer clashes with a type of Apia.
- `Apia.Eluvion` needs Eluvion 0.5.0 or later.

## Rejected

- Our own types beside those of Replycate: an app would translate one into the other at every read.
- `NoSuch<Post>` with the entity as the type: its content would have to be a `Post`, and there is none.
