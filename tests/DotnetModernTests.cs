using System.Text.Json;
using Xunit;

namespace Trysac.DotnetModern.Tests;

/// <summary>Unit and end-to-end fixture tests for all SK038 rules and CLI behavior.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1707:Identifiers should not contain underscores", Justification = "Test method naming convention")]
public class DotnetModernTests
{
    [Fact]
    public void Rule01_DetectsResultWaitAndGetResult_AndIgnoresAwait()
    {
        const string badCode = """
            using System.Threading.Tasks;
            public class Sample {
                public int Run(Task<int> t) => t.Result;
                public void Block(Task t) { t.Wait(); t.GetAwaiter().GetResult(); }
            }
            """;
        var findings = DotnetAnalyzer.AnalyzeContent("Sample.cs", badCode, RuleArea.App);
        Assert.Equal(3, findings.Count(f => f.RuleId == "SK038-R01"));

        const string goodCode = """
            using System.Threading.Tasks;
            public class Sample {
                // t.Result inside comment is ignored
                public async Task<int> RunAsync(Task<int> t) => await t;
            }
            """;
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("Sample.cs", goodCode, RuleArea.App));
    }

    [Fact]
    public void Rule02_DetectsAsyncVoid_AndAllowsEventHandlers()
    {
        const string badCode = """
            using System.Threading.Tasks;
            public class Worker {
                public async void ProcessJob(int id) { await Task.Delay(id); }
            }
            """;
        var findings = DotnetAnalyzer.AnalyzeContent("Worker.cs", badCode, RuleArea.App);
        Assert.Single(findings, f => f.RuleId == "SK038-R02");

        const string goodCode = """
            using System;
            using System.Threading.Tasks;
            public class Handler {
                public async void OnLoaded(object? sender, EventArgs e) { await Task.CompletedTask; }
                public async Task ProcessJobAsync(int id) { await Task.Delay(id); }
            }
            """;
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("Handler.cs", goodCode, RuleArea.App));
    }

    [Fact]
    public void Rule03_DetectsNewHttpClient_AndAllowsHttpClientFactory()
    {
        const string badCode = """
            using System.Net.Http;
            public class Api {
                public HttpClient Make() => new HttpClient();
            }
            """;
        var findings = DotnetAnalyzer.AnalyzeContent("Api.cs", badCode, RuleArea.App);
        Assert.Single(findings, f => f.RuleId == "SK038-R03");

        const string goodCode = """
            using System.Net.Http;
            public class Api {
                public HttpClient Make(IHttpClientFactory factory) => factory.CreateClient("api");
            }
            """;
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("Api.cs", goodCode, RuleArea.App));
    }

    [Fact]
    public void Rule04_DetectsSingletonWithDbContext_AndAllowsScopedOrFactory()
    {
        const string badCode = """
            using Microsoft.Extensions.DependencyInjection;
            public class CacheService {
                private readonly AppDbContext _db;
                public CacheService(AppDbContext db) { _db = db; }
                public static void Register(IServiceCollection s) => s.AddSingleton<CacheService>();
            }
            """;
        var findings = DotnetAnalyzer.AnalyzeContent("CacheService.cs", badCode, RuleArea.App);
        Assert.Single(findings, f => f.RuleId == "SK038-R04");

        const string goodCode = """
            using Microsoft.EntityFrameworkCore;
            using Microsoft.Extensions.DependencyInjection;
            public class CacheService {
                private readonly IDbContextFactory<AppDbContext> _factory;
                public CacheService(IDbContextFactory<AppDbContext> factory) { _factory = factory; }
                public static void Register(IServiceCollection s) => s.AddSingleton<CacheService>();
            }
            """;
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("CacheService.cs", goodCode, RuleArea.App));
    }

    [Fact]
    public void Rule05_DetectsLooseConfigurationReads_AndAllowsOptionsPattern()
    {
        const string badCode = """
            using Microsoft.Extensions.Configuration;
            public class BillingService {
                public string GetKey(IConfiguration config) => config["Billing:SecretKey"];
            }
            """;
        var findings = DotnetAnalyzer.AnalyzeContent("BillingService.cs", badCode, RuleArea.App);
        Assert.Single(findings, f => f.RuleId == "SK038-R05");

        const string goodCode = """
            using Microsoft.Extensions.Options;
            public class BillingService {
                public string GetKey(IOptions<BillingOptions> opts) => opts.Value.Key;
            }
            """;
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("BillingService.cs", goodCode, RuleArea.App));
    }

    [Fact]
    public void Rule06_DetectsIncludeInForeachAndPrematureToList_AndAllowsBatchedQuery()
    {
        const string badCode = """
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading.Tasks;
            using Microsoft.EntityFrameworkCore;
            public class OrderRepo {
                private readonly AppDbContext _db;
                public async Task Load(IEnumerable<int> ids) {
                    foreach (var id in ids) {
                        var item = await _db.Orders.AsNoTracking().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id);
                    }
                    var filtered = _db.Orders.AsNoTracking().ToList().Where(x => x.Active);
                }
            }
            """;
        var findings = DotnetAnalyzer.AnalyzeContent("OrderRepo.cs", badCode, RuleArea.EfCore);
        Assert.Equal(2, findings.Count(f => f.RuleId == "SK038-R06"));

        const string goodCode = """
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading.Tasks;
            using Microsoft.EntityFrameworkCore;
            public class OrderRepo {
                private readonly AppDbContext _db;
                public async Task Load(IReadOnlyCollection<int> ids) {
                    var items = await _db.Orders.AsNoTracking().Include(x => x.Lines).Where(x => ids.Contains(x.Id)).ToListAsync();
                }
            }
            """;
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("OrderRepo.cs", goodCode, RuleArea.EfCore));
    }

    [Fact]
    public void Rule07_DetectsDropColumnInUp_AndAllowsRenameOrDownDrop()
    {
        const string badCode = """
            using Microsoft.EntityFrameworkCore.Migrations;
            public partial class BadMigration : Migration {
                protected override void Up(MigrationBuilder migrationBuilder) {
                    migrationBuilder.DropColumn(name: "OldName", table: "Users");
                }
            }
            """;
        var findings = DotnetAnalyzer.AnalyzeContent("Migrations/BadMigration.cs", badCode, RuleArea.EfCore);
        Assert.Single(findings, f => f.RuleId == "SK038-R07");

        const string goodCode = """
            using Microsoft.EntityFrameworkCore.Migrations;
            public partial class GoodMigration : Migration {
                protected override void Up(MigrationBuilder migrationBuilder) {
                    migrationBuilder.RenameColumn(name: "OldName", table: "Users", newName: "DisplayName");
                }
                protected override void Down(MigrationBuilder migrationBuilder) {
                    migrationBuilder.DropTable(name: "TempTable");
                }
            }
            """;
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("Migrations/GoodMigration.cs", goodCode, RuleArea.EfCore));
    }

    [Fact]
    public void Rule08_DetectsMissingAsNoTracking_AndAllowsTrackedWritesOrNoTrackingReads()
    {
        const string badCode = """
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading.Tasks;
            using Microsoft.EntityFrameworkCore;
            public class Reader {
                private readonly AppDbContext _db;
                public Task<List<User>> GetActiveAsync() => _db.Users.Where(u => u.Active).ToListAsync();
            }
            """;
        var findings = DotnetAnalyzer.AnalyzeContent("Reader.cs", badCode, RuleArea.EfCore);
        Assert.Single(findings, f => f.RuleId == "SK038-R08");

        const string goodReadCode = """
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading.Tasks;
            using Microsoft.EntityFrameworkCore;
            public class Reader {
                private readonly AppDbContext _db;
                public Task<List<User>> GetActiveAsync() => _db.Users.AsNoTracking().Where(u => u.Active).ToListAsync();
            }
            """;
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("Reader.cs", goodReadCode, RuleArea.EfCore));

        const string goodWriteCode = """
            using System.Threading.Tasks;
            using Microsoft.EntityFrameworkCore;
            public class Writer {
                private readonly AppDbContext _db;
                public async Task DeactivateAsync(int id) {
                    var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
                    await _db.SaveChangesAsync();
                }
            }
            """;
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("Writer.cs", goodWriteCode, RuleArea.EfCore));
    }

    [Fact]
    public void EndToEnd_PositiveAndNegativeFixtures_AreaFiltering_AndDeterministicOutput()
    {
        var positiveDir = Path.Combine(AppContext.BaseDirectory, "fixtures", "positive");
        var negativeDir = Path.Combine(AppContext.BaseDirectory, "fixtures", "negative");

        // 1. Clean project returns exit 0
        using var cleanOut = new StringWriter();
        using var cleanErr = new StringWriter();
        int cleanExit = CliRunner.Run(["check", negativeDir, "--format", "md"], cleanOut, cleanErr);
        Assert.Equal(0, cleanExit);
        Assert.Contains("No findings detected.", cleanOut.ToString(), StringComparison.Ordinal);

        // 2. Positive fixtures return exit 1 and include all 8 rules SK038-R01..SK038-R08
        using var jsonOut1 = new StringWriter();
        using var jsonErr1 = new StringWriter();
        int posExit1 = CliRunner.Run(["check", positiveDir, "--format", "json", "--area", "all"], jsonOut1, jsonErr1);
        Assert.Equal(1, posExit1);

        using var jsonOut2 = new StringWriter();
        using var jsonErr2 = new StringWriter();
        int posExit2 = CliRunner.Run(["check", positiveDir, "--format", "json", "--area", "all"], jsonOut2, jsonErr2);
        Assert.Equal(1, posExit2);

        // Byte-identical across 2 runs
        Assert.Equal(jsonOut1.ToString(), jsonOut2.ToString());

        using var doc = JsonDocument.Parse(jsonOut1.ToString());
        var ruleIds = doc.RootElement.GetProperty("findings")
            .EnumerateArray()
            .Select(e => e.GetProperty("ruleId").GetString()!)
            .Distinct()
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();
        Assert.Equal(
            ["SK038-R01", "SK038-R02", "SK038-R03", "SK038-R04", "SK038-R05", "SK038-R06", "SK038-R07", "SK038-R08"],
            ruleIds);

        // 3. --area efcore omits R01-R05
        using var efOut = new StringWriter();
        using var efErr = new StringWriter();
        int efExit = CliRunner.Run(["check", positiveDir, "--format", "json", "--area", "efcore"], efOut, efErr);
        Assert.Equal(1, efExit);
        using var efDoc = JsonDocument.Parse(efOut.ToString());
        var efRuleIds = efDoc.RootElement.GetProperty("findings")
            .EnumerateArray()
            .Select(e => e.GetProperty("ruleId").GetString()!)
            .Distinct()
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();
        Assert.Equal(["SK038-R06", "SK038-R07", "SK038-R08"], efRuleIds);

        // 4. --area app omits R06-R08
        using var appOut = new StringWriter();
        using var appErr = new StringWriter();
        int appExit = CliRunner.Run(["check", positiveDir, "--format", "md", "--area", "app"], appOut, appErr);
        Assert.Equal(1, appExit);
        Assert.Contains("SK038-R01", appOut.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("SK038-R06", appOut.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("unknown-cmd")]
    [InlineData("check")]
    [InlineData("check", "./nonexistent-path-xyz")]
    [InlineData("check", ".", "--format", "xml")]
    [InlineData("check", ".", "--area", "invalid")]
    [InlineData("check", ".", "--unknown")]
    [InlineData("check", ".", "extra-arg")]
    public void CliRunner_ReturnsExitCode2_OnUsageErrors(params string[] args)
    {
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        var filtered = args.Where(a => !string.IsNullOrEmpty(a)).ToArray();
        int code = CliRunner.Run(filtered, stdout, stderr);
        Assert.Equal(CliRunner.ExitUsageError, code);
        Assert.NotEmpty(stderr.ToString());
    }

    [Fact]
    public void Analyzer_EnforcesSizeLimits_AndHandlesSingleFileAndComments()
    {
        var oversized = new string('a', DotnetAnalyzer.MaxFileBytes + 10);
        var ex = Assert.Throws<DotnetModernException>(() => DotnetAnalyzer.AnalyzeContent("Big.cs", oversized));
        Assert.Equal("file_too_large", ex.Code);

        Assert.Throws<DotnetModernException>(() => DotnetAnalyzer.AnalyzePath("   "));
        Assert.Throws<DotnetModernException>(() => DotnetAnalyzer.AnalyzeContent("   ", "class C {}"));

        // Block comments and non-C# files
        const string blockCommented = "/* task.Result; new HttpClient(); */\npublic class Clean {}";
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("Clean.cs", blockCommented));
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("App.csproj", "<Project />"));

        // Single file analysis on disk
        var singleFile = Path.Combine(AppContext.BaseDirectory, "fixtures", "positive", "AppIssues.cs");
        var report = DotnetAnalyzer.AnalyzePath(singleFile, RuleArea.App);
        Assert.True(report.TotalFindings >= 5);

        // Path not found check
        var exNotFound = Assert.Throws<DotnetModernException>(() => DotnetAnalyzer.AnalyzePath(Path.Combine(AppContext.BaseDirectory, "fixtures", "does-not-exist")));
        Assert.Equal("path_not_found", exNotFound.Code);

        // Null argument checks
        Assert.Throws<ArgumentNullException>(() => DotnetAnalyzer.AnalyzePath(null!));
        Assert.Throws<ArgumentNullException>(() => DotnetAnalyzer.AnalyzeContent(null!, "class C {}"));
        Assert.Throws<ArgumentNullException>(() => DotnetAnalyzer.AnalyzeContent("A.cs", null!));

        // Message truncation check
        var longMsg = new string('x', 250);
        var customEx = new DotnetModernException("custom_code", longMsg, new InvalidOperationException("inner"));
        Assert.Equal(200, customEx.Message.Length);
        Assert.Equal("custom_code", customEx.Code);

        var emptyEx = new DotnetModernException("code", "");
        Assert.Equal("dotnet-modern error", emptyEx.Message);

        var shortEx = new DotnetModernException("code", "short message");
        Assert.Equal("short message", shortEx.Message);
        Assert.Equal("code", shortEx.Code);

        // Models and RuleCatalog unit tests
        Assert.Equal("app", RuleCatalog.ToWireName(RuleArea.App));
        Assert.Equal("efcore", RuleCatalog.ToWireName(RuleArea.EfCore));
        Assert.Equal("all", RuleCatalog.ToWireName(RuleArea.All));
        Assert.Equal(8, RuleCatalog.All.Count);

        foreach (var rule in RuleCatalog.All)
        {
            Assert.True(RuleCatalog.MatchesArea(rule, RuleArea.All));
            Assert.True(RuleCatalog.MatchesArea(rule, rule.Area));
            var otherArea = rule.Area == RuleArea.App ? RuleArea.EfCore : RuleArea.App;
            Assert.False(RuleCatalog.MatchesArea(rule, otherArea));
        }

        // ReportFormatter checks
        var emptyReport = new AnalysisReport(RuleArea.All, []);
        var mdEmpty = ReportFormatter.Format(emptyReport, OutputFormat.Markdown);
        Assert.Contains("No findings detected.", mdEmpty, StringComparison.Ordinal);

        var jsonEmpty = ReportFormatter.Format(emptyReport, OutputFormat.Json);
        Assert.Contains("\"totalFindings\": 0", jsonEmpty, StringComparison.Ordinal);

        var singleFinding = new Finding("SK038-R01", "app", "error", "Test.cs", 10, 5, "Test message");
        var reportWithFinding = new AnalysisReport(RuleArea.App, [singleFinding]);
        var mdWithFinding = ReportFormatter.Format(reportWithFinding, OutputFormat.Markdown);
        Assert.Contains("SK038-R01", mdWithFinding, StringComparison.Ordinal);
        Assert.Contains("Test.cs:10", mdWithFinding, StringComparison.Ordinal);

        Assert.Throws<ArgumentNullException>(() => ReportFormatter.Format(null!, OutputFormat.Json));
        Assert.Throws<ArgumentNullException>(() => ReportFormatter.FormatJson(null!));
        Assert.Throws<ArgumentNullException>(() => ReportFormatter.FormatMarkdown(null!));
        Assert.Throws<DotnetModernException>(() => ReportFormatter.Format(emptyReport, (OutputFormat)99));

        // CliRunner null checks
        Assert.Throws<ArgumentNullException>(() => CliRunner.Run(null!, new StringWriter(), new StringWriter()));
        Assert.Throws<ArgumentNullException>(() => CliRunner.Run([], null!, new StringWriter()));
        Assert.Throws<ArgumentNullException>(() => CliRunner.Run([], new StringWriter(), null!));

        // BlankInputException constructors
        var defaultBlank = new BlankInputException();
        Assert.Equal("blank_input", defaultBlank.Code);
        Assert.Equal("input is blank", defaultBlank.Message);
        var customBlank = new BlankInputException("custom blank");
        Assert.Equal("custom blank", customBlank.Message);
        var innerBlank = new BlankInputException("custom blank with inner", new InvalidOperationException());
        Assert.Equal("custom blank with inner", innerBlank.Message);

        // Additional analyzer branch tests for coverage
        // R04: Singleton variations (SingletonService, [Singleton])
        const string singletonServiceCode = """
            public class Svc : SingletonService {
                private readonly AppDbContext _db;
                public Svc(AppDbContext db) { _db = db; }
            }
            """;
        var r04Findings1 = DotnetAnalyzer.AnalyzeContent("Svc.cs", singletonServiceCode, RuleArea.App);
        Assert.Single(r04Findings1, f => f.RuleId == "SK038-R04");

        const string singletonAttrCode = """
            [Singleton]
            public class Svc2 {
                private readonly AppDbContext _db;
                public Svc2(AppDbContext db) { _db = db; }
            }
            """;
        var r04Findings2 = DotnetAnalyzer.AnalyzeContent("Svc2.cs", singletonAttrCode, RuleArea.App);
        Assert.Single(r04Findings2, f => f.RuleId == "SK038-R04");

        const string singletonLineFallback = """
            [Singleton]
            public class SvcFallback : MyService {
                // DbContext is mentioned on same or different line
                AppDbContext? Db => null;
            }
            """;
        Assert.Single(DotnetAnalyzer.AnalyzeContent("SvcFallback.cs", singletonLineFallback, RuleArea.App));

        // R04 negative: AddDbContext or : DbContext or IDbContextFactory
        const string dbContextSubclass = """
            using Microsoft.Extensions.DependencyInjection;
            public class CustomDbContext : DbContext {
                public static void Reg(IServiceCollection s) => s.AddSingleton<CustomDbContext>();
            }
            """;
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("CustomDbContext.cs", dbContextSubclass, RuleArea.App));

        // R05: GetValue<T>("key"), GetSection ignored
        const string r05GetValue = """
            public class CfgTest {
                public string Read(IConfiguration config) => config.GetValue<string>("Some:Key");
                public object ReadSection(IConfiguration config) => config.GetSection("Some");
            }
            """;
        var r05Findings = DotnetAnalyzer.AnalyzeContent("CfgTest.cs", r05GetValue, RuleArea.App);
        Assert.Single(r05Findings, f => f.RuleId == "SK038-R05");

        // R06: for and while loops with Include / FirstOrDefaultAsync etc.
        const string r06OtherLoops = """
            using Microsoft.EntityFrameworkCore;
            public class LoopTest {
                private readonly AppDbContext _db;
                public async Task ForLoop(int count) {
                    for (int i = 0; i < count; i++) {
                        var o = await _db.Orders.FirstOrDefaultAsync();
                    }
                    while (count > 0) {
                        var c = await _db.Orders.CountAsync();
                        count--;
                    }
                }
            }
            """;
        var r06Findings = DotnetAnalyzer.AnalyzeContent("LoopTest.cs", r06OtherLoops, RuleArea.EfCore);
        Assert.Equal(2, r06Findings.Count(f => f.RuleId == "SK038-R06"));

        // R07: DropTable in Up
        const string r07DropTable = """
            using Microsoft.EntityFrameworkCore.Migrations;
            public partial class DropTbl : Migration {
                protected override void Up(MigrationBuilder migrationBuilder) {
                    migrationBuilder.DropTable(name: "OldTable");
                }
            }
            """;
        var r07Findings = DotnetAnalyzer.AnalyzeContent("DropTbl.cs", r07DropTable, RuleArea.EfCore);
        Assert.Single(r07Findings, f => f.RuleId == "SK038-R07");

        // R08: variations like _context, dbContext, ToArrayAsync, and write operations like Add, Remove, Update
        const string r08ContextVariants = """
            using Microsoft.EntityFrameworkCore;
            public class R08Variants {
                private readonly AppDbContext _context;
                public Task<Order[]> ReadArr() => _context.Orders.ToArrayAsync();
            }
            """;
        var r08ArrFindings = DotnetAnalyzer.AnalyzeContent("R08Variants.cs", r08ContextVariants, RuleArea.EfCore);
        Assert.Single(r08ArrFindings, f => f.RuleId == "SK038-R08");

        const string r08WriteOps = """
            using Microsoft.EntityFrameworkCore;
            public class R08Writes {
                private readonly AppDbContext dbContext;
                public void DoAdd(Order o) { dbContext.Orders.Add(o); }
                public void DoRemove(Order o) { dbContext.Orders.Remove(o); }
                public void DoUpdate(Order o) { dbContext.Orders.Update(o); }
                public async Task DoAddAsync(Order o) { await dbContext.Orders.AddAsync(o); }
            }
            """;
        Assert.Empty(DotnetAnalyzer.AnalyzeContent("R08Writes.cs", r08WriteOps, RuleArea.EfCore));

        // File too large on disk
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile, new string('x', DotnetAnalyzer.MaxFileBytes + 10));
            var exFileTooLarge = Assert.Throws<DotnetModernException>(() => DotnetAnalyzer.AnalyzePath(tempFile));
            Assert.Equal("file_too_large", exFileTooLarge.Code);
        }
        finally
        {
            File.Delete(tempFile);
        }

        // Deep directory tree triggering max_depth_exceeded
        var tempDir = Path.Combine(Path.GetTempPath(), "dotnet-modern-deep-" + Guid.NewGuid().ToString("N"));
        try
        {
            var cur = tempDir;
            for (int d = 0; d <= DotnetAnalyzer.MaxDirectoryDepth + 1; d++)
            {
                cur = Path.Combine(cur, "sub");
            }
            Directory.CreateDirectory(cur);
            File.WriteAllText(Path.Combine(cur, "Test.cs"), "class A {}");
            var exDepth = Assert.Throws<DotnetModernException>(() => DotnetAnalyzer.AnalyzePath(tempDir));
            Assert.Equal("max_depth_exceeded", exDepth.Code);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }

        // Ignored directories (bin, obj, .git, node_modules) and non-cs files in directory
        var tempDir2 = Path.Combine(Path.GetTempPath(), "dotnet-modern-ignored-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(Path.Combine(tempDir2, "bin"));
            File.WriteAllText(Path.Combine(tempDir2, "bin", "Bad.cs"), "class B { void M(Task t) { t.Wait(); } }");
            Directory.CreateDirectory(Path.Combine(tempDir2, "obj"));
            File.WriteAllText(Path.Combine(tempDir2, "obj", "Bad.cs"), "class B { void M(Task t) { t.Wait(); } }");
            Directory.CreateDirectory(Path.Combine(tempDir2, ".git"));
            File.WriteAllText(Path.Combine(tempDir2, ".git", "Bad.cs"), "class B { void M(Task t) { t.Wait(); } }");
            Directory.CreateDirectory(Path.Combine(tempDir2, "node_modules"));
            File.WriteAllText(Path.Combine(tempDir2, "node_modules", "Bad.cs"), "class B { void M(Task t) { t.Wait(); } }");
            File.WriteAllText(Path.Combine(tempDir2, "appsettings.json"), "{}");
            File.WriteAllText(Path.Combine(tempDir2, "App.csproj"), "<Project />");
            File.WriteAllText(Path.Combine(tempDir2, "readme.txt"), "hello");

            var rep = DotnetAnalyzer.AnalyzePath(tempDir2);
            Assert.Equal(0, rep.TotalFindings);
        }
        finally
        {
            if (Directory.Exists(tempDir2))
            {
                Directory.Delete(tempDir2, recursive: true);
            }
        }

        // R06 query inside loop: ThenInclude, SingleOrDefaultAsync, AnyAsync
        const string r06LoopMore = """
            using Microsoft.EntityFrameworkCore;
            public class LoopMore {
                private readonly AppDbContext _db;
                public async Task DoCheck(List<int> ids) {
                    foreach (var id in ids) {
                        var hasAny = await _db.Orders.AnyAsync(o => o.CustomerId == id);
                        var single = await _db.Orders.Include(o => o.Items).ThenInclude(i => i.ToString()).SingleOrDefaultAsync(o => o.CustomerId == id);
                    }
                }
            }
            """;
        var r06MoreFindings = DotnetAnalyzer.AnalyzeContent("LoopMore.cs", r06LoopMore, RuleArea.EfCore);
        Assert.True(r06MoreFindings.Count >= 2);

        // R07 Up/Down transitions and curly brace resets
        const string r07UpDownTransitions = """
            using Microsoft.EntityFrameworkCore.Migrations;
            public partial class MultiMigration : Migration {
                protected override void Up(MigrationBuilder migrationBuilder) {
                    migrationBuilder.RenameColumn(name: "A", table: "T", newName: "B");
                }
                protected override void Down(MigrationBuilder migrationBuilder) {
                    migrationBuilder.DropTable(name: "T");
                }
                protected override void Up(MigrationBuilder migrationBuilder) {
                    migrationBuilder.DropColumn(name: "C", table: "T");
                }
            }
            """;
        var r07TransFindings = DotnetAnalyzer.AnalyzeContent("MultiMigration.cs", r07UpDownTransitions, RuleArea.EfCore);
        Assert.Single(r07TransFindings, f => f.RuleId == "SK038-R07");

        // R08 SingleOrDefaultAsync
        const string r08SingleAsync = """
            using Microsoft.EntityFrameworkCore;
            public class R08Single {
                private readonly AppDbContext _db;
                public Task<Order> ReadOne() => _db.Orders.SingleOrDefaultAsync();
            }
            """;
        var r08SingleFindings = DotnetAnalyzer.AnalyzeContent("R08Single.cs", r08SingleAsync, RuleArea.EfCore);
        Assert.Single(r08SingleFindings, f => f.RuleId == "SK038-R08");
    }
}
