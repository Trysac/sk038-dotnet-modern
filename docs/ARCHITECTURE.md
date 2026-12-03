# Architecture

## Overview
`Trysac.DotnetModern` is a deterministic static analyzer library and CLI tool built for .NET 10.

## Key Components
- **`CliRunner`**: Entrance point for CLI interaction, handles argument parsing, stream injection, and exit code management.
- **`DotnetAnalyzer`**: The core analysis engine. Performs lexical analysis using `GeneratedRegex` patterns to find violations.
- **`RuleCatalog`**: Stores metadata for rules SK038-R01 to SK038-R08.
- **`ReportFormatter`**: Transforms `AnalysisReport` objects into JSON or Markdown strings with consistent line endings.
- **`Models`**: Immutable data records (e.g., `Finding`, `AnalysisReport`, `RuleMetadata`) that define the data contract of the analyzer.