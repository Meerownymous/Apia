---
status: accepted
---

# The rules of terms ship as two packages

Amends [ADR-0062](0062-the-package-warns-of-a-hot-entity.md): `Apia.Snippers` also serves apps.

## Decision

The rules about the terms of queries and warps ship as two packages, made of the project `Apia.Snippers`:

| Package | A broken rule |
| --- | --- |
| `Apia.Snippers.Harsh` | fails the build |
| `Apia.Snippers.Tolerant` | is a warning |

Eluvion and Snippers have the same two packages.

## Why

An app that writes a warp can make the same mistakes as Apia. If a warp is made for the wrong terms, it never answers,
and the query stays slow without an error. Only the build can show that early.

A project chooses the severity with the package, so it doesn't need a list of ids.

## Consequences

- `Apia.Modelling` stays in the Apia package and only warns. Its rules are about how an app stores its data, and every
  app needs them.
- With both packages, the build stops with `APIA901_PackageChoice`. If Harsh can't run, it stops with
  `APIA902_SkippedRules`.
- `scripts/package-check` builds `tests/Apia.Canary` with each package. A rule without a breach there fails the check.
- The template doesn't install a package, because a new project has no warp yet.

## Rejected

- The three rules inside the Apia package: an update of Apia could turn a green build red.
- One package with severities in the `.editorconfig`: each new rule needs a new line.
