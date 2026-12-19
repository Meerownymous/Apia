---
status: accepted
---

# A project starts from a template

## Decision

The package `Apia.Templates` brings two templates. `dotnet new apia` starts a project with two use cases, their tests
and an `AGENTS.md`. `dotnet new apia-agents` gives the `AGENTS.md` alone. Both take the file from
`templates/apia/AGENTS.md`, and `CLAUDE.md` points to it.

## Why

Apia leads the consumers of the library to a right model, and warns them of a wrong one before the code is written. A
consumer, or their agent, copies the code they find. So the template shows a like as a fact, and a test in which two
likes overlap.

## Consequences

- Advice for agents is collected in one file. `docs/writing.md` says what earns an entry.
- The file is a copy from the day the project began. What an analyzer can find goes into `Apia.Modelling`.
- `scripts/template-check` packs the library, starts a project from the template and runs its tests. CI runs it.

## Rejected

- A file inside the package of Apia: agents seldom open the package cache.
- A list of notes beside the file: the two drift apart.
- The rules of `CLAUDE.md`: they hold the style of this repo, and a project of others has its own.

## Measured

Three language models wrote nine use cases each from the README without its section on modelling, once with
`AGENTS.md`. One run for each model and case.

| | Without | With |
| --- | --- | --- |
| A stock kept as one number | 3 of 3 | 0 of 3 |
| Warnings APIA7001 | 7 | 0 |
| Names the compiler could not find | 81 | 19 |

Every one of the 19 was `EntityIndexes`. In each round one model named one type argument of `Match` where it takes
three. Both joined the file after these runs.
