# Deterministic lexical and structural static analysis for .NET 8-10 and EF Core rules

Status: accepted (generated, pending human review)

## Context

Developers and coding agents need a fast, zero-dependency, deterministic static analyzer and CLI for C#/.NET 8-10 and Entity Framework Core (rules SK038-R01 through SK038-R08) that runs without executing untrusted code, reading environment variables, or making network requests, paired with a self-contained POSIX sh/awk Lite skill.

## Decision

Implement a comment-stripping, brace-tracking deterministic C# analyzer in the standard library with explicit file-size and directory-depth bounds, a CLI runner supporting --format json|md and --area app|efcore|all, and POSIX awk/sh scripts for the Lite and Pro skill packs.

## Consequences

Analysis is fast, repeatable byte-for-byte across runs, safe against untrusted repositories, and requires zero external NuGet dependencies while maintaining high test coverage.
