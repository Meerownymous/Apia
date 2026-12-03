---
name: performance-review
description: "Hunt performance bottlenecks in the library along two axes: Shape (what does the code cost per operation — algorithmic cost, repeated IO, lock scope, allocation?) and Load (what does it actually do under large workloads and concurrency, measured on every backend?). Runs both as parallel sub-agents, generates its own fake data, and reports numbers side by side. Use when the user asks about performance, bottlenecks, throughput, scaling, load, benchmarks, or says something is slow."
---

Two-axis performance review of the library as it stands:

- **Shape**: what each operation costs by construction — algorithmic cost, IO per call, how wide a lock reaches, work repeated per entity or per type.
- **Load**: what it costs in fact, measured against **every backend** under large workloads and under concurrency, on data this review generates itself.

Both axes run as **parallel sub-agents** so they don't pollute each other's context, then this skill aggregates. Start every sub-agent with a fresh context window.

A finding is worth reporting when it names **where** the cost sits and **which seam** carries the fix. ADR-0008 fixes four seams — the backend, the store of one entity type, a query through an override, the scope — and a bottleneck is relieved by replacing a part at one of them, never by a use case working around it. A finding with no seam is a finding with no remedy.

## Process

### 1. Pin the scope

Default to all three backends and three workload sizes (1, 1 000, 50 000 entities), concurrency 1, 8 and 64. Take whatever the user named instead.

Postgres is the backend whose numbers matter most and the one a local run silently drops: without `APIA_POSTGRES_CONNECTION` its third of the suite skips by name. Start a database first — the commands are in [build-and-test.md](../../../docs/agents/build-and-test.md#postgres-is-skipped-unless-a-database-is-running). Done when a run reports `Skipped: 0`.

### 2. Read what the design already says it costs

These are the costs the library chose on purpose. Report them as confirmations or as regressions against their own stated bound, never as discoveries:

- `docs/adr/0009-the-one-commit-step-is-the-mediums-own.md`, Consequences: every commit **and every read** of a Ram or File memory takes the memory's turn, so commits competing for nothing wait, and each File read opens the directory's lock file. Postgres has nobody wait. Measure the gap this predicts.
- `docs/adr/0004-commit-protects-query-decisions-by-answer-comparison.md`: a commit costs as much as the questions it has to ask again. Guardrail 4 (a commit counter per entity type) and guardrail 7 (locks only on the types a query declares) are the bounds. Where answer comparison has landed, measure against those.
- `docs/adr/0008-four-seams-one-transaction.md`: hot counters belong in a projection read through an override, not in a write seam. A finding that asks for a new way to write contradicts this ADR; say so (see `docs/agents/domain.md`).
- `README.md`, the commit atomicity and racing tables: what each backend promises, and therefore what it is allowed to spend.

### 3. Spawn both sub-agents in parallel

Issue both calls together, in the foreground, and aggregate what they return.

**Shape sub-agent prompt** carries:

- The source tree to read: `src/Apia`, `src/Apia.Ram`, `src/Apia.File`, `src/Apia.Postgres`.
- The ADR costs from step 2, quoted.
- The brief: "Report, per file and member, every operation whose cost grows with something the caller does not control: a read that touches the whole file or table to answer about one entity, work repeated per entity where one call would do, a lock held across IO, a stream settled into a list, an allocation per element on a hot path, a query asked again where a counter would answer. For each, name the growth (per entity, per type, per commit, per read), the seam from ADR-0008 that carries the fix, and whether an ADR already accepted this cost. Order by what a thousandfold workload would feel. Under 400 words."

**Load sub-agent prompt** carries:

- The scope from step 1.
- The whole of [`LOAD-HARNESS.md`](LOAD-HARNESS.md), pasted in: it is how the agent writes, runs and removes the harness, and the agent has no other access to it.
- The brief: "Build the harness, generate the fake data, and measure every case in it against every backend in scope. Report a table of numbers per backend per case, then the three cases with the widest spread between backends, then anything whose cost grew worse than linearly with the workload. Report concurrency separately: throughput at each level, and the share of commits that went `Stale`. Say which numbers you measured and which you could not, and why. Under 400 words."

Where no database is reachable, the Load agent runs Ram and File and says so rather than reporting partial coverage as full.

### 4. Aggregate

Present the two reports under `## Shape` and `## Load`, verbatim or lightly cleaned. Keep them separate: the axes disagree usefully, and the disagreement is the finding.

Close with the numbers table, then one line per bottleneck worth acting on: where it sits, what it costs, which seam carries the fix. A bottleneck an ADR already priced in is named as that, not as news.

## Why two axes

- Code that reads expensively and never runs hot → **Shape flags it, Load does not.** Deprioritise.
- Code that reads cheaply and collapses at scale → **Load flags it, Shape does not.** This is the one that matters: it means a cost nobody designed, usually a lock reaching further than its own comment claims or a round trip per element.

Reporting them separately is what keeps a clean reading from burying a measurement.
