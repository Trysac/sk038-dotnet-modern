# Usage Guide

`dotnet-modern` inspects `.cs`, `.csproj`, `appsettings*.json`, and Entity Framework Core `Migrations/` files for modern .NET 8-10 and EF Core anti-patterns.

## Command Syntax

```text
dotnet-modern check <path> [--format json|md] [--area app|efcore|all]
```

### Positional Arguments

- `check`: Required subcommand.
- `<path>`: Path to a single file or directory to analyze.

### Flags

- `--format json|md`: Output format. Defaults to `md` when omitted.
  - `json`: Deterministic JSON report containing a `findings` array and `summary` counts.
  - `md`: Deterministic Markdown table summarizing all findings.
- `--area app|efcore|all`: Rule filter. Defaults to `all` when omitted.
  - `app`: Runs application modernization rules (`SK038-R01` through `SK038-R05`).
  - `efcore`: Runs Entity Framework Core rules (`SK038-R06` through `SK038-R08`).
  - `all`: Runs all rules (`SK038-R01` through `SK038-R08`).

## Exit Codes

- `0`: Clean run; zero findings matched the selected area.
- `1`: One or more findings matched the selected area.
- `2`: Usage error (missing command, unknown flag, invalid `--format` or `--area` value, or missing target path).

## Determinism and Safety Guarantees

- Files are discovered and sorted in ordinal lexicographical order using normalized POSIX relative paths.
- Findings are sorted by `(FilePath, Line, Column, RuleId)`.
- No network calls, no environment variable reads, and no execution of analyzed code.
- Files larger than `MaxFileBytes` (1 MiB) or directory trees deeper than `MaxDirectoryDepth` (32 levels) throw `DotnetModernException`.
