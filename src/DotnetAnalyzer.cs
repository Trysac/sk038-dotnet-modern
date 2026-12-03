using System.Text;
using System.Text.RegularExpressions;

namespace Trysac.DotnetModern;

/// <summary>Deterministic static analyzer for C#/.NET 8-10 and EF Core source files.</summary>
public static partial class DotnetAnalyzer
{
    /// <summary>Maximum allowed size in bytes for a single source file (1 MiB).</summary>
    public const int MaxFileBytes = 1_048_576;

    /// <summary>Maximum allowed directory recursion depth.</summary>
    public const int MaxDirectoryDepth = 32;

    /// <summary>Maximum number of files analyzed in a single run.</summary>
    public const int MaxFilesCount = 2_048;

    [GeneratedRegex(@"\.Result\b|\.Wait\s*\(|\.GetAwaiter\s*\(\s*\)\s*\.\s*GetResult\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex R01MemberBlockingRegex();

    [GeneratedRegex(@"\basync\s+void\s+([A-Za-z0-9_]+)\s*\(([^)]*)\)", RegexOptions.CultureInvariant)]
    private static partial Regex R02AsyncVoidRegex();

    [GeneratedRegex(@"\bnew\s+HttpClient\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex R03HttpClientRegex();

    [GeneratedRegex(@"\b(_?[A-Za-z0-9_]*[Cc]onfig(?:uration)?)\s*\[\s*""[^""]+""\s*\]|\.GetValue\s*<[^>]+>\s*\(\s*""[^""]+""", RegexOptions.CultureInvariant)]
    private static partial Regex R05ConfigReadRegex();

    [GeneratedRegex(@"\b(foreach|for|while)\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex LoopHeaderRegex();

    [GeneratedRegex(@"\.\s*ToList(?:Async)?\s*\([^)]*\)\s*\.\s*Where\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex R06PrematureToListRegex();

    [GeneratedRegex(@"\.\s*(Include|ThenInclude|ToListAsync|FirstOrDefaultAsync|SingleOrDefaultAsync|CountAsync|AnyAsync)\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex R06EfQueryInLoopRegex();

    [GeneratedRegex(@"\bmigrationBuilder\s*\.\s*(DropColumn|DropTable)\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex R07DropMigrationRegex();

    [GeneratedRegex(@"\.\s*(ToListAsync|ToArrayAsync|FirstOrDefaultAsync|SingleOrDefaultAsync)\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex R08MaterializeRegex();

    /// <summary>Analyzes a file or directory path on disk and returns a deterministic report.</summary>
    /// <param name="targetPath">File or directory path to analyze.</param>
    /// <param name="area">Rule area filter.</param>
    /// <returns>An immutable <see cref="AnalysisReport"/>.</returns>
    /// <exception cref="DotnetModernException">Thrown when the path is invalid or exceeds safety limits.</exception>
    public static AnalysisReport AnalyzePath(string targetPath, RuleArea area = RuleArea.All)
    {
        ArgumentNullException.ThrowIfNull(targetPath);
        if (string.IsNullOrWhiteSpace(targetPath))
        {
            throw new DotnetModernException("invalid_path", "Target path must not be blank.");
        }

        if (File.Exists(targetPath))
        {
            var fullFile = Path.GetFullPath(targetPath);
            var displayPath = Path.GetFileName(fullFile);
            var content = ReadBoundedFile(fullFile);
            var findings = AnalyzeContent(displayPath, content, area);
            return new AnalysisReport(area, findings);
        }

        if (Directory.Exists(targetPath))
        {
            var rootDir = Path.GetFullPath(targetPath);
            var files = new List<string>();
            CollectFiles(rootDir, 0, files);
            files.Sort(StringComparer.Ordinal);

            var allFindings = new List<Finding>();
            foreach (var file in files)
            {
                var relPath = NormalizeRelativePath(rootDir, file);
                var content = ReadBoundedFile(file);
                allFindings.AddRange(AnalyzeContent(relPath, content, area));
            }

            return new AnalysisReport(area, SortFindings(allFindings));
        }

        throw new DotnetModernException("path_not_found", $"Target path does not exist: {targetPath}");
    }

    /// <summary>Analyzes an in-memory source text for the given file path and area filter.</summary>
    /// <param name="filePath">Relative file path (used for reporting and file-kind checks).</param>
    /// <param name="content">Source text to analyze.</param>
    /// <param name="area">Rule area filter.</param>
    /// <returns>Sorted list of findings for this file.</returns>
    /// <exception cref="DotnetModernException">Thrown when input exceeds <see cref="MaxFileBytes"/>.</exception>
    public static IReadOnlyList<Finding> AnalyzeContent(
        string filePath,
        string content,
        RuleArea area = RuleArea.All)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        ArgumentNullException.ThrowIfNull(content);

        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new DotnetModernException("invalid_path", "File path must not be blank.");
        }

        if (Encoding.UTF8.GetByteCount(content) > MaxFileBytes)
        {
            throw new DotnetModernException("file_too_large", $"Input exceeds maximum size of {MaxFileBytes} bytes.");
        }

        var normalizedPath = filePath.Replace('\\', '/');
        if (!normalizedPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        var rawLines = SplitLines(content);
        var strippedLines = StripCommentsPreservingLines(rawLines);
        var findings = new List<Finding>();

        if (RuleCatalog.MatchesArea(RuleCatalog.R01, area))
        {
            CheckAppRules(normalizedPath, strippedLines, findings);
        }

        if (RuleCatalog.MatchesArea(RuleCatalog.R06, area))
        {
            CheckEfCoreRules(normalizedPath, strippedLines, findings);
        }

        return SortFindings(findings);
    }

    private static void CheckAppRules(string filePath, string[] lines, List<Finding> findings)
    {
        bool fileHasSingletonAttrOrReg = false;
        int singletonLine = 0;
        bool fileInjectsDbContext = false;
        int dbContextLine = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            int lineNumber = i + 1;

            // SK038-R01: .Result, .Wait(), .GetAwaiter().GetResult()
            var r01Matches = R01MemberBlockingRegex().Matches(line);
            foreach (Match match in r01Matches)
            {
                findings.Add(CreateFinding(RuleCatalog.R01, filePath, lineNumber, match.Index + 1));
            }

            // SK038-R02: async void outside event handlers
            var r02Match = R02AsyncVoidRegex().Match(line);
            if (r02Match.Success)
            {
                var parameters = r02Match.Groups[2].Value;
                if (!parameters.Contains("EventArgs", StringComparison.Ordinal))
                {
                    findings.Add(CreateFinding(RuleCatalog.R02, filePath, lineNumber, r02Match.Index + 1));
                }
            }

            // SK038-R03: new HttpClient()
            var r03Match = R03HttpClientRegex().Match(line);
            if (r03Match.Success)
            {
                findings.Add(CreateFinding(RuleCatalog.R03, filePath, lineNumber, r03Match.Index + 1));
            }

            // SK038-R04 tracking: Singleton capturing Scoped DbContext
            if (line.Contains("AddSingleton", StringComparison.Ordinal) ||
                line.Contains("SingletonService", StringComparison.Ordinal) ||
                line.Contains("[Singleton]", StringComparison.Ordinal))
            {
                fileHasSingletonAttrOrReg = true;
                if (singletonLine == 0)
                {
                    singletonLine = lineNumber;
                }
            }

            if (line.Contains("DbContext", StringComparison.Ordinal) &&
                !line.Contains("IDbContextFactory", StringComparison.Ordinal) &&
                !line.Contains("AddDbContext", StringComparison.Ordinal) &&
                !Regex.IsMatch(line, @":\s*DbContext\b") &&
                !Regex.IsMatch(line, @"class\s+\w+\s*:\s*.*DbContext") &&
                !Regex.IsMatch(line, @"AddSingleton\s*<\s*\w*DbContext\s*>"))
            {
                fileInjectsDbContext = true;
                if (dbContextLine == 0)
                {
                    dbContextLine = lineNumber;
                }
            }

            // SK038-R05: Raw configuration string keys
            var r05Match = R05ConfigReadRegex().Match(line);
            if (r05Match.Success && !line.Contains("GetSection", StringComparison.Ordinal) && !line.Contains("BindConfiguration", StringComparison.Ordinal))
            {
                findings.Add(CreateFinding(RuleCatalog.R05, filePath, lineNumber, r05Match.Index + 1));
            }
        }

        if (fileHasSingletonAttrOrReg && fileInjectsDbContext)
        {
            int reportLine = dbContextLine > 0 ? dbContextLine : singletonLine;
            findings.Add(CreateFinding(RuleCatalog.R04, filePath, reportLine, 1));
        }
    }

    private static void CheckEfCoreRules(string filePath, string[] lines, List<Finding> findings)
    {
        CheckR06LoopAndToList(filePath, lines, findings);
        CheckR07MigrationDrops(filePath, lines, findings);
        CheckR08MissingAsNoTracking(filePath, lines, findings);
    }

    private static void CheckR06LoopAndToList(string filePath, string[] lines, List<Finding> findings)
    {
        int loopBraceDepth = -1;
        bool pendingLoopBrace = false;

        int currentBraceDepth = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            int lineNumber = i + 1;

            var prematureMatch = R06PrematureToListRegex().Match(line);
            if (prematureMatch.Success)
            {
                findings.Add(CreateFinding(RuleCatalog.R06, filePath, lineNumber, prematureMatch.Index + 1));
            }

            if (LoopHeaderRegex().IsMatch(line))
            {
                pendingLoopBrace = true;
            }

            int openBraces = CountChar(line, '{');
            int closeBraces = CountChar(line, '}');

            if (pendingLoopBrace && openBraces > 0)
            {
                loopBraceDepth = currentBraceDepth + 1;
                pendingLoopBrace = false;
            }

            currentBraceDepth += openBraces;

            bool insideLoop = loopBraceDepth > 0 && currentBraceDepth >= loopBraceDepth;
            if (insideLoop)
            {
                var queryMatch = R06EfQueryInLoopRegex().Match(line);
                if (queryMatch.Success)
                {
                    findings.Add(CreateFinding(RuleCatalog.R06, filePath, lineNumber, queryMatch.Index + 1));
                }
            }

            currentBraceDepth -= closeBraces;
            if (loopBraceDepth > 0 && currentBraceDepth < loopBraceDepth)
            {
                loopBraceDepth = -1;
            }
        }
    }

    private static void CheckR07MigrationDrops(string filePath, string[] lines, List<Finding> findings)
    {
        bool inUpMethod = false;
        int upBraceDepth = -1;
        bool pendingUpBrace = false;
        int currentBraceDepth = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            int lineNumber = i + 1;

            if (line.Contains("void Up(", StringComparison.Ordinal) && line.Contains("MigrationBuilder", StringComparison.Ordinal))
            {
                pendingUpBrace = true;
            }
            else if (line.Contains("void Down(", StringComparison.Ordinal) && line.Contains("MigrationBuilder", StringComparison.Ordinal))
            {
                inUpMethod = false;
                pendingUpBrace = false;
                upBraceDepth = -1;
            }

            int openBraces = CountChar(line, '{');
            int closeBraces = CountChar(line, '}');

            if (pendingUpBrace && openBraces > 0)
            {
                inUpMethod = true;
                upBraceDepth = currentBraceDepth + 1;
                pendingUpBrace = false;
            }

            currentBraceDepth += openBraces;

            if (inUpMethod)
            {
                var dropMatch = R07DropMigrationRegex().Match(line);
                if (dropMatch.Success)
                {
                    findings.Add(CreateFinding(RuleCatalog.R07, filePath, lineNumber, dropMatch.Index + 1));
                }
            }

            currentBraceDepth -= closeBraces;
            if (inUpMethod && currentBraceDepth < upBraceDepth)
            {
                inUpMethod = false;
                upBraceDepth = -1;
            }
        }
    }

    private static void CheckR08MissingAsNoTracking(string filePath, string[] lines, List<Finding> findings)
    {
        bool hasDbContextUsage = false;
        bool hasSaveChanges = false;
        bool hasAsNoTracking = false;
        int firstMaterializeLine = 0;
        int firstMaterializeCol = 1;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.Contains("DbContext", StringComparison.Ordinal) ||
                line.Contains("_db.", StringComparison.Ordinal) ||
                line.Contains("_context.", StringComparison.Ordinal) ||
                line.Contains("dbContext.", StringComparison.Ordinal))
            {
                hasDbContextUsage = true;
            }

            if (line.Contains("SaveChanges", StringComparison.Ordinal) ||
                line.Contains(".Add(", StringComparison.Ordinal) ||
                line.Contains(".AddAsync(", StringComparison.Ordinal) ||
                line.Contains(".Remove(", StringComparison.Ordinal) ||
                line.Contains(".Update(", StringComparison.Ordinal))
            {
                hasSaveChanges = true;
            }

            if (line.Contains("AsNoTracking", StringComparison.Ordinal))
            {
                hasAsNoTracking = true;
            }

            var matMatch = R08MaterializeRegex().Match(line);
            if (matMatch.Success && firstMaterializeLine == 0)
            {
                firstMaterializeLine = i + 1;
                firstMaterializeCol = matMatch.Index + 1;
            }
        }

        if (hasDbContextUsage && !hasSaveChanges && !hasAsNoTracking && firstMaterializeLine > 0)
        {
            findings.Add(CreateFinding(RuleCatalog.R08, filePath, firstMaterializeLine, firstMaterializeCol));
        }
    }

    private static Finding CreateFinding(RuleMetadata rule, string filePath, int line, int column) =>
        new(
            rule.Id,
            RuleCatalog.ToWireName(rule.Area),
            rule.Severity,
            filePath,
            line,
            column,
            rule.Message);

    private static IReadOnlyList<Finding> SortFindings(List<Finding> findings) =>
        [.. findings
            .OrderBy(f => f.FilePath, StringComparer.Ordinal)
            .ThenBy(f => f.Line)
            .ThenBy(f => f.Column)
            .ThenBy(f => f.RuleId, StringComparer.Ordinal)];

    private static void CollectFiles(string dir, int depth, List<string> results)
    {
        if (depth > MaxDirectoryDepth)
        {
            throw new DotnetModernException("max_depth_exceeded", $"Directory depth exceeds limit of {MaxDirectoryDepth}.");
        }

        foreach (var file in Directory.GetFiles(dir))
        {
            var name = Path.GetFileName(file);
            if (IsSupportedFile(name))
            {
                if (results.Count >= MaxFilesCount)
                {
                    throw new DotnetModernException("too_many_files", $"Repository exceeds limit of {MaxFilesCount} files.");
                }

                results.Add(file);
            }
        }

        foreach (var subDir in Directory.GetDirectories(dir))
        {
            var dirName = Path.GetFileName(subDir);
            if (dirName is "bin" or "obj" or ".git" or "node_modules")
            {
                continue;
            }

            CollectFiles(subDir, depth + 1, results);
        }
    }

    private static bool IsSupportedFile(string fileName) =>
        fileName.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
        fileName.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) ||
        (fileName.StartsWith("appsettings", StringComparison.OrdinalIgnoreCase) &&
         fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase));

    private static string ReadBoundedFile(string path)
    {
        var info = new FileInfo(path);
        if (info.Length > MaxFileBytes)
        {
            throw new DotnetModernException("file_too_large", $"File exceeds maximum size of {MaxFileBytes} bytes.");
        }

        return File.ReadAllText(path, Encoding.UTF8);
    }

    private static string NormalizeRelativePath(string rootDir, string filePath)
    {
        var rel = Path.GetRelativePath(rootDir, filePath);
        return rel.Replace('\\', '/');
    }

    private static string[] SplitLines(string content)
    {
        var normalized = content.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        return normalized.Split('\n');
    }

    private static string[] StripCommentsPreservingLines(string[] rawLines)
    {
        var result = new string[rawLines.Length];
        bool inBlockComment = false;

        for (int i = 0; i < rawLines.Length; i++)
        {
            var line = rawLines[i];
            var sb = new StringBuilder(line.Length);
            int j = 0;
            while (j < line.Length)
            {
                if (inBlockComment)
                {
                    if (j + 1 < line.Length && line[j] == '*' && line[j + 1] == '/')
                    {
                        inBlockComment = false;
                        j += 2;
                        sb.Append("  ");
                    }
                    else
                    {
                        sb.Append(' ');
                        j++;
                    }
                }
                else if (j + 1 < line.Length && line[j] == '/' && line[j + 1] == '/')
                {
                    break;
                }
                else if (j + 1 < line.Length && line[j] == '/' && line[j + 1] == '*')
                {
                    inBlockComment = true;
                    sb.Append("  ");
                    j += 2;
                }
                else
                {
                    sb.Append(line[j]);
                    j++;
                }
            }

            result[i] = sb.ToString();
        }

        return result;
    }

    private static int CountChar(string text, char target)
    {
        int count = 0;
        foreach (char c in text)
        {
            if (c == target)
            {
                count++;
            }
        }

        return count;
    }
}
