# .NET 8-10 Modernization Checklist (Lite)

## Async and Concurrency (SK038-R01, SK038-R02)

- [ ] Replace `.Result`, `.Wait()`, and `.GetAwaiter().GetResult()` with `await`.
- [ ] Replace `async void` methods with `async Task` (except UI/framework event handlers taking `EventArgs`).
- [ ] Pass `CancellationToken` to asynchronous APIs.

## HTTP Clients (SK038-R03)

- [ ] Replace `new HttpClient()` in services or endpoints with `IHttpClientFactory` or typed clients registered via `builder.Services.AddHttpClient<T>()`.

## Dependency Injection and Configuration (SK038-R04, SK038-R05)

- [ ] Never inject a Scoped `DbContext` into a Singleton service; use `IDbContextFactory<TContext>` or Scoped lifetime.
- [ ] Bind configuration sections to strongly-typed classes with `AddOptions<T>().BindConfiguration(...).ValidateOnStart()`.

## Entity Framework Core Quick Checks (SK038-R06, SK038-R07, SK038-R08)

- [ ] Avoid running EF Core queries or `Include(...)` inside `foreach` loops; batch IDs with `Where(x => ids.Contains(x.Id))`.
- [ ] Filter with `.Where(...)` before calling `.ToListAsync()`.
- [ ] Inspect `Up(MigrationBuilder)` for accidental `DropColumn` or `DropTable` statements before applying migrations.
- [ ] Add `.AsNoTracking()` to read-only queries.
