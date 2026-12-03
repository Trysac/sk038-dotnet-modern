namespace Trysac.DotnetModern;

/// <summary>Command-line interface runner for <c>dotnet-modern</c>.</summary>
public static class CliRunner
{
    /// <summary>Exit code when no findings are discovered.</summary>
    public const int ExitOk = 0;

    /// <summary>Exit code when one or more findings are discovered.</summary>
    public const int ExitFindings = 1;

    /// <summary>Exit code when command-line arguments or target paths are invalid.</summary>
    public const int ExitUsageError = 2;

    /// <summary>Executes the CLI command with the provided arguments and output streams.</summary>
    /// <param name="args">Command-line arguments: <c>check &lt;path&gt; [--format json|md] [--area app|efcore|all]</c>.</param>
    /// <param name="stdout">Standard output writer.</param>
    /// <param name="stderr">Standard error writer.</param>
    /// <returns>0 on clean run, 1 when findings are present, 2 on usage error.</returns>
    public static int Run(IReadOnlyList<string> args, TextWriter stdout, TextWriter stderr)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);

        if (args.Count < 2 || !string.Equals(args[0], "check", StringComparison.Ordinal))
        {
            stderr.Write("Usage: dotnet-modern check <path> [--format json|md] [--area app|efcore|all]\n");
            return ExitUsageError;
        }

        string? targetPath = null;
        var format = OutputFormat.Markdown;
        var area = RuleArea.All;

        int i = 1;
        while (i < args.Count)
        {
            var arg = args[i];
            if (string.Equals(arg, "--format", StringComparison.Ordinal))
            {
                if (i + 1 >= args.Count || !TryParseFormat(args[i + 1], out format))
                {
                    stderr.Write("Invalid or missing value for --format. Expected 'json' or 'md'.\n");
                    return ExitUsageError;
                }

                i += 2;
            }
            else if (string.Equals(arg, "--area", StringComparison.Ordinal))
            {
                if (i + 1 >= args.Count || !TryParseArea(args[i + 1], out area))
                {
                    stderr.Write("Invalid or missing value for --area. Expected 'app', 'efcore', or 'all'.\n");
                    return ExitUsageError;
                }

                i += 2;
            }
            else if (arg.StartsWith('-'))
            {
                stderr.Write($"Unknown flag: {arg}\n");
                return ExitUsageError;
            }
            else if (targetPath is null)
            {
                targetPath = arg;
                i++;
            }
            else
            {
                stderr.Write($"Unexpected positional argument: {arg}\n");
                return ExitUsageError;
            }
        }

        if (string.IsNullOrWhiteSpace(targetPath))
        {
            stderr.Write("Missing required <path> argument.\n");
            return ExitUsageError;
        }

        try
        {
            var report = DotnetAnalyzer.AnalyzePath(targetPath, area);
            var formatted = ReportFormatter.Format(report, format);
            stdout.Write(formatted);
            return report.TotalFindings == 0 ? ExitOk : ExitFindings;
        }
        catch (DotnetModernException ex)
        {
            stderr.Write($"Error ({ex.Code}): {ex.Message}\n");
            return ExitUsageError;
        }
    }

    private static bool TryParseFormat(string value, out OutputFormat format)
    {
        if (string.Equals(value, "json", StringComparison.Ordinal))
        {
            format = OutputFormat.Json;
            return true;
        }

        if (string.Equals(value, "md", StringComparison.Ordinal))
        {
            format = OutputFormat.Markdown;
            return true;
        }

        format = OutputFormat.Markdown;
        return false;
    }

    private static bool TryParseArea(string value, out RuleArea area)
    {
        if (string.Equals(value, "app", StringComparison.Ordinal))
        {
            area = RuleArea.App;
            return true;
        }

        if (string.Equals(value, "efcore", StringComparison.Ordinal))
        {
            area = RuleArea.EfCore;
            return true;
        }

        if (string.Equals(value, "all", StringComparison.Ordinal))
        {
            area = RuleArea.All;
            return true;
        }

        area = RuleArea.All;
        return false;
    }
}
