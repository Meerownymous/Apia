# Build and test

In a sandboxed agent session, build and run the suite with:

```bash
dotnet build Apia.sln --no-restore /nodeReuse:false /m:1
dotnet test tests/Apia.Tests --no-restore /nodeReuse:false /m:1
```

CI runs `dotnet test --configuration Release` with none of these flags, and that is correct: each one
works around a restriction on the agent's machine, and the repo itself needs none of them.

## What each flag answers

| Flag | Without it |
| --- | --- |
| `/nodeReuse:false /m:1` | MSBuild's parallel worker nodes never come up, and the build sits there until the tool times out. Single-node, the whole solution builds in under a second. |
| `--no-restore` | `dotnet restore` reaches for `api.nuget.org`, hangs for exactly five minutes — NuGet's HTTP timeout — and then prints `Build FAILED` above `0 Error(s)`. There is no error line at all, so at low verbosity the failure reads as a hang. Every package is already in `~/.nuget/packages`, and both `project.assets.json` files exist. |

## Running the tests needs local port binding

VSTest opens a local TCP port to reach its testhost, so where local port binding is off the run aborts
at `Socket.Bind` with `Permission denied` before a single test executes — including every test that was
already green. `RunConfiguration.InIsolation=false` does not avoid it, and no substitute runner can be
fetched while restore is blocked.

`sandbox.network.allowLocalBinding: true` in the user's Claude Code settings opens it, and it applies
without a restart. The decision is the user's: ask for it, and say plainly that no test runs until it
is made.

## The Terminal panel runs the suite

In Claude Code the Terminal panel runs outside the sandbox: the suite runs there, and `docker start apia-pg` starts a
container made before. A fresh worktree needs one `dotnet restore` first, with `api.nuget.org` allowed.

## Postgres is skipped unless a database is running

`APIA_POSTGRES_CONNECTION` names the database the Postgres third of the contract suite runs against.
Where it is unset, that third reports as skipped by name, which is the design the
[readme's Testing section](../../README.md#testing) describes. Say which backends a local run actually
covered.

Every run works in a database of its own, `apia_run_<guid>`, made on that server before the first test and
dropped behind the last one (`OwnDatabaseTestFramework`). The user in the connection string therefore needs the right
to create databases. A run that is killed leaves its database behind.

A sandboxed session cannot start one: the docker socket is denied, and `colima start` needs to bind
ports and create a VM. The user can, from their own terminal, and the harness asks nothing more of the
database than a reachable server — `PostgresBackend` sets `AutoCreateSchemaObjects` and gives every
memory a schema of its own, so a throwaway container is enough. Hand them these, which mirror CI's
service exactly:

```bash
colima start
```

```bash
docker run -d --name apia-pg -p 5432:5432 -e POSTGRES_USER=apia -e POSTGRES_PASSWORD=apia -e POSTGRES_DB=apia postgres:16
```

```bash
APIA_POSTGRES_CONNECTION='Host=localhost;Port=5432;Database=apia;Username=apia;Password=apia' dotnet test tests/Apia.Tests
```

A run that reports `53300: sorry, too many clients already` has run the server out of connections
Every memory in the suite brings a Marten store with a pool of its own, and
a stock `postgres:16` takes a hundred clients in all. `PostgresBackend` bounds each pool and prunes its
idle connections within the second, which is what keeps the concurrent cases inside that budget — a new
case that releases many branches at once is the thing to look at when the message returns.
