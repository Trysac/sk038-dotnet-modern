# Project record

## Objective
To provide an automated, deterministic static analysis tool for modernizing C#/.NET 8-10 services, focusing on async/await correctness, dependency injection lifetimes, configuration management, and Entity Framework Core performance and safety.

## Scope
- Analysis of `.cs` source files, `.csproj` project files, and `appsettings*.json`.
- Implementation of specific rules: SK038-R01 through SK038-R08.
- CLI and library API for rule enforcement.
- Support for JSON and Markdown reporting.

## Out of Scope
- Execution of EF Core migrations.
- Database connectivity or runtime environment checks.
- Analysis of Blazor, MAUI, Azure Functions, or Entra/Identity specific code.

## Effort metrics

| Metric | Value |
|---|---|
| Tokens (input / output) | 3773849 / 39707 |
| Hours (human) | pending measurement |
| Cost (USD) | 1.8988 |

## Factory run sk038 (measured from API usage)

| Date (UTC) | Phase | Model | Batch | Input | Output | Cache write | Cache read | Cost (USD) |
|---|---|---|---|---|---|---|---|---|
| 2026-12-03 | generation | google/gemini-4-argon | yes | 6988 | 26293 | 0 | 0 | 0.5538 |
| 2026-12-03 | fix-1 | google/gemini-3.8-flash | no | 426600 | 3038 | 0 | 812805 | 0.3923 |
| 2026-12-03 | fix-2 | google/gemini-3.8-flash | no | 192808 | 1714 | 0 | 678621 | 0.2019 |
| 2026-12-03 | fix-3 | google/gemini-3.8-flash | no | 817156 | 6316 | 0 | 499514 | 0.6740 |
| 2026-12-03 | fix-4 | google/gemini-3.8-flash | no | 61932 | 887 | 0 | 254621 | 0.0689 |
| 2026-12-03 | docs | google/gemini-3.1-flash-lite | no | 22804 | 1459 | 0 | 0 | 0.0079 |

Total: $1.8988. Prices: vertex line, as measured by its adapter. Providers serve the current version of each model id, so the date tells which version answered; versions, launch stages and price sources per line are in the factory's model register (docs/MODELS.md).
