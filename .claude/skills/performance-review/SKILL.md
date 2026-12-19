---
name: performance-review
description: "Hunt performance bottlenecks in a codebase along two axes: Shape (what does the code cost per operation — algorithmic cost, repeated IO, lock scope, allocation?) and Load (what does it actually do under large workloads and concurrency, measured on every backend it supports?). Runs both as parallel sub-agents, generates its own fake data, and reports numbers side by side. Use when the user asks about performance, bottlenecks, throughput, scaling, load, benchmarks, or says something is slow."
---

Two-axis performance review of the code as it stands:

- **Shape**: what each operation costs by construction — algorithmic cost, IO per call, how wide a lock reaches, work repeated per item or per type.
- **Load**: what it costs in fact, measured against **every backend** the code supports (storage engine, driver, adapter, runtime target) under large workloads and under concurrency, on data this review generates itself.

Both axes run as **parallel sub-agents** so they don't pollute each other's context, then this skill aggregates. Start every sub-agent with a fresh context window.

A finding is worth reporting when it names **where** the cost sits and **which seam** carries the fix: the place where one part can be replaced without its callers working around it. Take the seams from the repo's profile or the project's architecture docs; where they name none, the module boundary is the seam. A finding with no seam is a finding with no remedy.

## Process

### 0. Read the repo's profile

Everything this skill knows about one repository lives in that repository, in `docs/agents/performance-review.md`: its backends and how to start them, its seams, the costs it priced in, where a harness goes, the traps a harness falls into, the defaults.

- **The profile exists**: read it, and let it answer steps 1 and 2. Where the code has moved past it — a backend in the source the profile does not list, a decision record newer than the profile — tell the user and offer to run [SETUP.md](SETUP.md) again.
- **The profile is missing**: offer the user the setup in [SETUP.md](SETUP.md) before the review. It analyses the repo and writes the profile in dialogue with them. If they decline, run the review on what steps 1 and 2 find by themselves.

### 1. Pin the scope

Take the backends from the profile, or find every backend the code runs against in the source tree, the README and the test setup. Default to all of them and to the profile's workload sizes and concurrency levels; without a profile, three workload sizes (1, 1 000, 50 000 items) and concurrency 1, 8 and 64. Take whatever the user named instead.

A backend that needs infrastructure — a database, a queue, a remote service — is the one a local run silently drops, because its tests skip when it is missing. Start it first, with the profile's command or the one the project documents. Done when a run reports none of its tests skipped.

### 2. Read what the design already says it costs

Take the priced-in costs from the profile, and add any decision record newer than it. Without a profile, search the decision records (`docs/adr/` or wherever the project keeps them), the domain docs and the README for costs the project chose on purpose: locks it accepts, work it repeats knowingly, what each backend promises and is therefore allowed to spend, bounds it set itself. Quote each one.

Report these as confirmations or as regressions against their own stated bound. A finding that asks for something a recorded decision rules out names that record.

### 3. Spawn both sub-agents in parallel

Issue both calls together, in the foreground, and aggregate what they return.

**Shape sub-agent prompt** carries:

- The source tree to read: the core and every backend from step 1.
- The design costs from step 2, quoted, and the seams.
- The brief: "Report, per file and member, every operation whose cost grows with something the caller does not control: a read that touches a whole file or table to answer about one item, work repeated per item where one call would do, a lock held across IO, a stream settled into a list, an allocation per element on a hot path, a query asked again where a counter would answer. For each, name the growth (per item, per type, per write, per read), the seam that carries the fix, and whether a recorded decision already accepted this cost. Order by what a thousandfold workload would feel. One or two lines per operation."

**Load sub-agent prompt** carries:

- The scope from step 1, and how the project builds, tests and starts its infrastructure.
- The whole of [`LOAD-HARNESS.md`](LOAD-HARNESS.md), pasted in: it is how the agent writes, runs and removes the harness, and the agent has no other access to it.
- The profile's harness home and known traps, pasted in, where a profile exists.
- The brief: "Build the harness, generate the fake data, and measure every case in it against every backend in scope. Report a table of numbers per backend per case, then the three cases with the widest spread between backends, then anything whose cost grew worse than linearly with the workload. Report concurrency separately: throughput at each level, and the share of writes rejected as conflicts. Say which numbers you measured and which you could not, and why. Under 400 words beside the table."

Where a backend's infrastructure is unreachable, the Load agent measures the others and names the one it left out.

### 4. Aggregate

Present the two reports under `## Shape` and `## Load`, verbatim or lightly cleaned. Keep them separate: the axes disagree usefully, and the disagreement is the finding.

Close with the numbers table, then one line per bottleneck worth acting on: where it sits, what it costs, which seam carries the fix. A bottleneck a recorded decision already priced in is named as such.

## Why two axes

- Code that reads expensively and never runs hot → **Shape flags it, Load does not.** Deprioritise.
- Code that reads cheaply and collapses at scale → **Load flags it, Shape does not.** This is the one that matters: it means a cost nobody designed, usually a lock reaching further than its own comment claims or a round trip per element.

Reporting them separately is what keeps a clean reading from burying a measurement.
