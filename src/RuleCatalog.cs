namespace Trysac.DotnetModern;

/// <summary>Catalog of all SK038 modernization rules.</summary>
public static class RuleCatalog
{
    /// <summary>Rule SK038-R01: Sync-over-async blocking calls.</summary>
    public static readonly RuleMetadata R01 = new(
        "SK038-R01",
        "Sync-over-async blocking call",
        RuleArea.App,
        "error",
        "Synchronous blocking on async task ('.Result', '.Wait()', or '.GetAwaiter().GetResult()') risks thread-pool starvation and deadlocks.");

    /// <summary>Rule SK038-R02: async void outside event handlers.</summary>
    public static readonly RuleMetadata R02 = new(
        "SK038-R02",
        "Async void method",
        RuleArea.App,
        "error",
        "Avoid 'async void' outside event handlers; return 'Task' or 'ValueTask' so exceptions and completion can be observed.");

    /// <summary>Rule SK038-R03: Direct new HttpClient() instantiation.</summary>
    public static readonly RuleMetadata R03 = new(
        "SK038-R03",
        "Direct HttpClient instantiation",
        RuleArea.App,
        "error",
        "Direct 'new HttpClient()' instantiation risks socket exhaustion; inject 'IHttpClientFactory' or a typed client instead.");

    /// <summary>Rule SK038-R04: Singleton service capturing scoped DbContext.</summary>
    public static readonly RuleMetadata R04 = new(
        "SK038-R04",
        "Singleton capturing scoped DbContext",
        RuleArea.App,
        "error",
        "Singleton service captures scoped 'DbContext'; use Scoped lifetime or inject 'IDbContextFactory<TContext>'.");

    /// <summary>Rule SK038-R05: Raw configuration key lookup instead of Options pattern.</summary>
    public static readonly RuleMetadata R05 = new(
        "SK038-R05",
        "Ad-hoc configuration key read",
        RuleArea.App,
        "error",
        "Configuration read with loose keys instead of strongly-typed Options pattern ('IOptions<T>' / 'ValidateOnStart').");

    /// <summary>Rule SK038-R06: EF Core query/Include inside loop (N+1) or ToList() before filtering.</summary>
    public static readonly RuleMetadata R06 = new(
        "SK038-R06",
        "EF Core N+1 query in loop or premature ToList()",
        RuleArea.EfCore,
        "error",
        "EF Core query or 'Include' inside a loop (N+1) or 'ToList()' before 'Where()'; filter in SQL and batch outside loops.");

    /// <summary>Rule SK038-R07: EF Core migration with DropColumn or DropTable data loss risk.</summary>
    public static readonly RuleMetadata R07 = new(
        "SK038-R07",
        "EF Core destructive migration (DropColumn/DropTable)",
        RuleArea.EfCore,
        "error",
        "EF Core migration contains 'DropColumn' or 'DropTable' in 'Up()', risking data loss; prefer 'RenameColumn'/'RenameTable' or expand-contract.");

    /// <summary>Rule SK038-R08: Read-only EF Core query missing AsNoTracking.</summary>
    public static readonly RuleMetadata R08 = new(
        "SK038-R08",
        "EF Core read-only query without AsNoTracking",
        RuleArea.EfCore,
        "error",
        "Read-only EF Core query is missing 'AsNoTracking()'; add '.AsNoTracking()' to avoid unnecessary change-tracking overhead.");

    /// <summary>All rules in deterministic order.</summary>
    public static IReadOnlyList<RuleMetadata> All { get; } = [R01, R02, R03, R04, R05, R06, R07, R08];

    /// <summary>Checks whether a rule is enabled under the specified area filter.</summary>
    /// <param name="rule">The rule metadata.</param>
    /// <param name="filter">The requested area filter.</param>
    /// <returns>True when the rule matches the area filter.</returns>
    public static bool MatchesArea(RuleMetadata rule, RuleArea filter)
    {
        ArgumentNullException.ThrowIfNull(rule);
        return filter == RuleArea.All || rule.Area == filter;
    }

    /// <summary>Returns the lowercase wire name for a <see cref="RuleArea"/>.</summary>
    /// <param name="area">The rule area.</param>
    /// <returns>Lowercase area string.</returns>
    public static string ToWireName(RuleArea area) => area switch
    {
        RuleArea.App => "app",
        RuleArea.EfCore => "efcore",
        _ => "all",
    };
}
