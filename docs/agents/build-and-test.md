# Build and test

In a sandboxed agent session, build and run the suite with:

```bash
dotnet build Apia.sln --no-restore /nodeReuse:false /m:1
dotnet test tests/Apia.Tests --no-restore /nodeReuse:false /m:1
```

`docs/dotnet-sandbox.md` in the maintainer's private Home repo says what each flag answers. It also
says why a test run needs local port binding, and how the Terminal panel runs the suite outside the sandbox. CI runs
`dotnet test --configuration Release` with none of these flags.

Single-node, the whole solution builds in under a second. In the Terminal panel, `docker start apia-pg` starts a
container made before.

## Postgres is skipped unless a database is running

`APIA_POSTGRES_CONNECTION` names the server the Postgres tests run against. Where it is unset, these tests report as
skipped, each by name. Say which backends a local run covered.

Every run works in a database of its own, `apia_run_<guid>`, made on that server before the first test and
dropped behind the last one (`OwnDatabaseTestFramework`). The user in the connection string therefore needs the right
to create databases. A run that is killed leaves its database behind.

A sandboxed session cannot start a server: it has no access to the docker socket, and `colima start` binds ports and
creates a VM. The user can start one from their own terminal. A throwaway container is enough, for every memory of the
tests creates a schema of its own. Hand the user these commands, which match the service of CI:

```bash
colima start
```

```bash
docker run -d --name apia-pg -p 5432:5432 -e POSTGRES_USER=apia -e POSTGRES_PASSWORD=apia -e POSTGRES_DB=apia postgres:16
```

```bash
APIA_POSTGRES_CONNECTION='Host=localhost;Port=5432;Database=apia;Username=apia;Password=apia' dotnet test tests/Apia.Tests
```

A run that reports `53300: sorry, too many clients already` has used up the connections of the server. A stock
`postgres:16` takes a hundred clients, and every memory of the suite has a pool of its own. `FreshPostgresMemories`
keeps each pool to 12 connections and closes idle ones after a second; `PostgresTheoryMemory` keeps it to 4. If the
message returns, look first at a new test that releases many branches at once.
