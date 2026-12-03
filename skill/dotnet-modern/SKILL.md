---
name: dotnet-modern
description: "Review and modernize C#/.NET 8-10 services: minimal APIs, async/await, DI lifetimes, options pattern, EF Core migrations and N+1 queries. Use on .cs, csproj and EF migrations."
---

# dotnet-modern (Lite)

Self-contained review workflow and POSIX scanner for modernizing C# and .NET 8-10 services.

## When to Use

- The user asks to review a .NET service or migrate `Startup.cs` / controllers to Minimal APIs.
- Code contains `.Result`, `.Wait()`, `.GetAwaiter().GetResult()`, or `async void`.
- Code instantiates `new HttpClient()` per request or reads `IConfiguration` keys manually.
- Reviewing EF Core queries or generated migrations.

## Agent Flow

1. Inspect `.csproj` files to confirm the Target Framework Moniker (`net8.0`, `net9.0`, or `net10.0`) and application bootstrap style (`Program.cs` vs `Startup.cs`).
2. Run the Lite scanner script on the target path to detect high-priority async and HTTP client anti-patterns (`SK038-R01` through `SK038-R03`).
3. Consult `references/checklist.md` to review DI lifetimes, Options configuration, and EF Core query/migration safety.
4. Propose minimal, targeted patches that preserve behavior.
5. Deliver a concise summary of findings and applied fixes.

## Running the Lite Scanner

Run the POSIX script directly (no build required):

```sh
sh skill/dotnet-modern/scripts/scan-lite.sh <path>
```

### Output and Exit Codes

Findings are printed in deterministic order as:

```text
file:line: RULE message
```

- `0`: No findings.
- `1`: One or more findings (`SK038-R01` to `SK038-R03`).
- `2`: Usage error (missing or invalid path).
