# Build and test

In a sandboxed agent session, build and run the suite with:

```bash
dotnet build Apia.sln --no-restore /nodeReuse:false /m:1
dotnet test tests/Apia.Tests --no-restore /nodeReuse:false /m:1
```

`docs/dotnet-sandbox.md` in the maintainer's private Home repo explains what each flag is for. It also
says why a test run needs local port binding, and how to run the suite in the Terminal panel, outside the sandbox. CI
runs `dotnet test --configuration Release` without any of these flags.

With a single build node, the whole solution builds in under a second. If the container already exists, start it in the
Terminal panel with `docker start apia-pg`.

## Postgres is skipped unless a database is running

The Postgres tests run against the server in `APIA_POSTGRES_CONNECTION`. If it isn't set, the run reports each of these
tests as skipped, by name. Say which backends a local run covered.

Every run creates its own database on that server, `apia_run_<guid>`, before the first test. It drops the database after
the last one (`OwnDatabaseTestFramework`). So the user in the connection string needs the right to create databases. If
a run is killed, its database stays behind.

A sandboxed session cannot start a server: it has no access to the docker socket, and `colima start` binds ports and
creates a VM. The user can start one from their own terminal. A throwaway container is enough, because every memory in
the tests creates its own schema. Give the user these commands, which match the Postgres service in CI:

```bash
colima start
```

```bash
docker run -d --name apia-pg -p 5432:5432 -e POSTGRES_USER=apia -e POSTGRES_PASSWORD=apia -e POSTGRES_DB=apia postgres:16
```

```bash
APIA_POSTGRES_CONNECTION='Host=localhost;Port=5432;Database=apia;Username=apia;Password=apia' dotnet test tests/Apia.Tests
```

If a run reports `53300: sorry, too many clients already`, it has used up the connections of the server. A stock
`postgres:16` takes a hundred clients, and every memory in the suite has its own pool. `FreshPostgresMemories`
keeps each pool to 12 connections and closes idle ones after a second. `PostgresTheoryMemory` keeps it to 4. If the
message comes back, first look for a new test that releases many branches at once.
