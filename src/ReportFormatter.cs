using System.Text;
using System.Text.Json;

namespace Trysac.DotnetModern;

/// <summary>Formats an <see cref="AnalysisReport"/> as deterministic JSON or Markdown.</summary>
public static class ReportFormatter
{
    private static readonly JsonWriterOptions IndentedOptions = new()
    {
        Indented = true,
    };

    /// <summary>Formats the report into the requested <see cref="OutputFormat"/>.</summary>
    /// <param name="report">The analysis report to format.</param>
    /// <param name="format">The desired output format.</param>
    /// <returns>Formatted report text with LF line endings.</returns>
    public static string Format(AnalysisReport report, OutputFormat format)
    {
        ArgumentNullException.ThrowIfNull(report);
        return format switch
        {
            OutputFormat.Json => FormatJson(report),
            OutputFormat.Markdown => FormatMarkdown(report),
            _ => throw new DotnetModernException("invalid_format", $"Unsupported output format: {format}"),
        };
    }

    /// <summary>Formats the report as deterministic JSON.</summary>
    /// <param name="report">The analysis report.</param>
    /// <returns>JSON string.</returns>
    public static string FormatJson(AnalysisReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, IndentedOptions))
        {
            writer.WriteStartObject();
            writer.WriteString("tool", "dotnet-modern");
            writer.WriteString("area", RuleCatalog.ToWireName(report.Area));
            writer.WriteNumber("totalFindings", report.TotalFindings);
            writer.WriteStartArray("findings");
            foreach (var finding in report.Findings)
            {
                writer.WriteStartObject();
                writer.WriteString("ruleId", finding.RuleId);
                writer.WriteString("area", finding.Area);
                writer.WriteString("severity", finding.Severity);
                writer.WriteString("file", finding.FilePath);
                writer.WriteNumber("line", finding.Line);
                writer.WriteNumber("column", finding.Column);
                writer.WriteString("message", finding.Message);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        var json = Encoding.UTF8.GetString(stream.ToArray());
        return json.Replace("\r\n", "\n", StringComparison.Ordinal) + "\n";
    }

    /// <summary>Formats the report as a deterministic Markdown document.</summary>
    /// <param name="report">The analysis report.</param>
    /// <returns>Markdown string.</returns>
    public static string FormatMarkdown(AnalysisReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var sb = new StringBuilder();
        sb.Append("# dotnet-modern report\n\n");
        sb.Append("Findings: ").Append(report.TotalFindings).Append('\n');

        if (report.TotalFindings == 0)
        {
            sb.Append("\nNo findings detected.\n");
            return sb.ToString();
        }

        sb.Append("\n| Rule | Area | Severity | Location | Message |\n");
        sb.Append("| --- | --- | --- | --- | --- |\n");
        foreach (var f in report.Findings)
        {
            sb.Append("| ")
              .Append(f.RuleId)
              .Append(" | ")
              .Append(f.Area)
              .Append(" | ")
              .Append(f.Severity)
              .Append(" | ")
              .Append(f.FilePath)
              .Append(':')
              .Append(f.Line)
              .Append(" | ")
              .Append(f.Message)
              .Append(" |\n");
        }

        return sb.ToString();
    }
}
