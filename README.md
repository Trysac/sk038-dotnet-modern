# dotnet-modern

Deterministic static analyzer and agent skill for reviewing and modernizing C#/.NET 8-10 services and Entity Framework Core codebases.

## Problem
Developers often mix legacy patterns (e.g., `Startup`, `.Result`, manual DI configuration) with modern C#/.NET 8-10 features. `dotnet-modern` provides immediate, actionable feedback to bring codebases up to current best practices.

## Install

Build the solution using the .NET 10 SDK:

```bash
dotnet build Library.sln
```

## Usage

Use the `Trysac.DotnetModern.CliRunner` API within your tooling or execute the CLI directly.

```csharp
using Trysac.DotnetModern;
using var stdout = new StringWriter();
using var stderr = new StringWriter();
int exitCode = CliRunner.Run(
    ["check", "./src", "--format", "md", "--area", "all"],
    stdout,
    stderr);
```

### Options
- `check <path>`: Analyze a file or directory.
- `--format json|md`: Set output to JSON or Markdown table.
- `--area app|efcore|all`: Filter rules by domain.

## Exit codes
| Code | Meaning |
| --- | --- |
| `0` | No findings detected. |
| `1` | One or more findings discovered. |
| `2` | Usage error (invalid path, unknown flag). |

## Why not existing linters?
Standard linters are heavy, often require full project compilation, and have complex configuration. `dotnet-modern` is designed specifically for agent skills: it is lightweight, deterministic, and requires no build or network access.

See [docs/SECURITY.md](docs/SECURITY.md) for threat boundaries.