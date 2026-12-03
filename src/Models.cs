namespace Trysac.DotnetModern;

/// <summary>Rule area filter for analysis.</summary>
public enum RuleArea
{
    /// <summary>All rules (both application and EF Core).</summary>
    All = 0,

    /// <summary>Application modernization rules (SK038-R01 through SK038-R05).</summary>
    App = 1,

    /// <summary>Entity Framework Core rules (SK038-R06 through SK038-R08).</summary>
    EfCore = 2,
}

/// <summary>Output format for CLI and report formatting.</summary>
public enum OutputFormat
{
    /// <summary>Human-readable Markdown table.</summary>
    Markdown = 0,

    /// <summary>Deterministic JSON document.</summary>
    Json = 1,
}

/// <summary>Describes a static analysis rule in the SK038 catalog.</summary>
/// <param name="Id">Stable rule identifier (e.g., SK038-R01).</param>
/// <param name="Title">Short title of the rule.</param>
/// <param name="Area">Rule area (<see cref="RuleArea.App"/> or <see cref="RuleArea.EfCore"/>).</param>
/// <param name="Severity">Severity level (always "error" for SK038 rules).</param>
/// <param name="Message">Actionable diagnostic message.</param>
public sealed record RuleMetadata(
    string Id,
    string Title,
    RuleArea Area,
    string Severity,
    string Message);

/// <summary>Represents a single finding discovered during source analysis.</summary>
/// <param name="RuleId">The rule identifier (SK038-R01..SK038-R08).</param>
/// <param name="Area">The lowercase area name ("app" or "efcore").</param>
/// <param name="Severity">The finding severity ("error").</param>
/// <param name="FilePath">Normalized POSIX relative path to the file.</param>
/// <param name="Line">1-based line number.</param>
/// <param name="Column">1-based column number.</param>
/// <param name="Message">Diagnostic explanation and remediation hint.</param>
public sealed record Finding(
    string RuleId,
    string Area,
    string Severity,
    string FilePath,
    int Line,
    int Column,
    string Message);

/// <summary>Immutable report produced by running the analyzer.</summary>
/// <param name="Area">The area filter that was applied.</param>
/// <param name="Findings">Sorted list of findings.</param>
public sealed record AnalysisReport(
    RuleArea Area,
    IReadOnlyList<Finding> Findings)
{
    /// <summary>Gets the total number of findings in the report.</summary>
    public int TotalFindings => Findings.Count;
}
