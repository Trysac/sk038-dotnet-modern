# Rule Reference

`dotnet-modern` implements eight deterministic rules grouped into two areas: `app` (`SK038-R01` to `SK038-R05`) and `efcore` (`SK038-R06` to `SK038-R08`).

## SK038-R01 — Sync-over-async blocking calls (`app`)

- **What**: Detects `.Result`, `.Wait()`, and `.GetAwaiter().GetResult()` on tasks.
- **Why**: Blocking threads waiting for asynchronous operations causes thread-pool starvation under load and deadlocks when a synchronization context is present.
- **Fix**: Propagate `async`/`await` all the way up the call chain (`await task`).
- **Heuristic caveat**: Matches task-blocking member invocations in `.cs` files after stripping comments and string literals.

## SK038-R02 — `async void` outside event handlers (`app`)

- **What**: Detects `async void` method declarations that do not match the `(object? sender, ...EventArgs e)` event handler signature.
- **Why**: Exceptions thrown in `async void` methods cannot be caught by callers and crash the process; callers also cannot await completion.
- **Fix**: Return `async Task` or `async ValueTask` instead.
- **Heuristic caveat**: Methods whose parameter list contains `EventArgs` are treated as UI/framework event handlers and excluded.

## SK038-R03 — Direct `new HttpClient()` instantiation (`app`)

- **What**: Detects `new HttpClient(...)` allocations in application code.
- **Why**: Disposing `HttpClient` per request leaves sockets in `TIME_WAIT` and exhausts ephemeral ports; keeping a naive static instance ignores DNS TTL changes.
- **Fix**: Register `builder.Services.AddHttpClient()` and inject `IHttpClientFactory` or a typed client.
- **Heuristic caveat**: Flags any `new HttpClient(` expression in non-comment code.

## SK038-R04 — Captive dependency: Singleton capturing `DbContext` (`app`)

- **What**: Detects `AddSingleton` registrations paired with `DbContext` usage or classes marked/registered as Singleton that inject a `DbContext`.
- **Why**: `DbContext` is not thread-safe and is designed as a short-lived Scoped unit of work. Capturing it in a Singleton causes concurrent-access exceptions and stale change tracking.
- **Fix**: Change the consumer lifetime to `AddScoped`, or inject `IDbContextFactory<TContext>` / `IServiceScopeFactory` into the Singleton.
- **Heuristic caveat**: Inspects DI registration blocks and classes injecting `*DbContext` within the same file.

## SK038-R05 — Ad-hoc `IConfiguration` string-key reads (`app`)

- **What**: Detects raw indexer reads (`configuration["Section:Key"]`) or `GetValue<T>("Section:Key")` calls on `IConfiguration` in services and controllers.
- **Why**: Scattered string keys bypass compile-time safety, startup validation, and reloadable strongly-typed configuration.
- **Fix**: Bind a strongly-typed POCO using `builder.Services.AddOptions<MyOptions>().BindConfiguration("Section").ValidateDataAnnotations().ValidateOnStart()` and inject `IOptions<MyOptions>` or `IOptionsSnapshot<MyOptions>`.
- **Heuristic caveat**: Triggers on configuration indexer access with colon-delimited keys or `.GetValue<...>(...)` calls outside `Program.cs` bootstrap binding.

## SK038-R06 — EF Core N+1 query in loop or premature `ToList()` (`efcore`)

- **What**: Detects EF Core queries (`Include(...)`, `FirstOrDefaultAsync(...)`, `ToListAsync(...)`, `Where(...)` on `DbContext` sets) executed inside `foreach`/`for`/`while` loops, or `.ToList()` / `.ToListAsync()` called immediately before `.Where(...)`.
- **Why**: Executing a database query per loop iteration causes N+1 round-trips; calling `ToList()` before `Where()` pulls the entire table into memory before filtering.
- **Fix**: Batch queries outside the loop with `Where(x => ids.Contains(x.Id))` and move `.Where(...)` before `.ToListAsync()`.
- **Heuristic caveat**: Tracks loop block braces and single-line fluent chains calling `.ToList().Where(...)` or `.ToListAsync().Where(...)`.

## SK038-R07 — Destructive EF Core migration (`DropColumn` / `DropTable`) (`efcore`)

- **What**: Detects `migrationBuilder.DropColumn(...)` and `migrationBuilder.DropTable(...)` inside the `Up(` method of EF Core migrations.
- **Why**: Dropping columns or tables in a single deployment destroys production data and breaks zero-downtime rolling upgrades (often generated accidentally when renaming a property).
- **Fix**: Use `RenameColumn` / `RenameTable` for renames, or follow an expand-contract multi-step migration strategy.
- **Heuristic caveat**: Scans inside `Up(MigrationBuilder ...)` bodies so rollback `Down(...)` methods are not falsely flagged.

## SK038-R08 — Read-only EF Core query missing `AsNoTracking()` (`efcore`)

- **What**: Detects read-only EF Core materialization chains (`_dbContext.<Set>.Where(...).ToListAsync()`, `.Select(...).ToListAsync()`, etc.) that omit `.AsNoTracking()` when `SaveChanges` / `SaveChangesAsync` is not called in the method or file.
- **Why**: Change tracking allocates snapshot objects for every entity returned, increasing memory pressure and CPU overhead on read-only endpoints.
- **Fix**: Add `.AsNoTracking()` (or `.AsNoTrackingWithIdentityResolution()`) to read-only `IQueryable` chains.
- **Heuristic caveat**: Only flags files containing `DbContext` query materialization (`ToListAsync`, `ToArrayAsync`, `FirstOrDefaultAsync`, `SingleOrDefaultAsync`) that do not call `SaveChanges` and do not include `AsNoTracking`.
