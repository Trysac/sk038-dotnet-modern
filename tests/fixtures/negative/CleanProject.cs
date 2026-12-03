namespace SampleApp;

public sealed class PaymentOptions
{
    public string Endpoint { get; init; } = string.Empty;
}

public sealed class CleanService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptions<PaymentOptions> _options;
    private readonly AppDbContext _db;

    public CleanService(IHttpClientFactory httpClientFactory, IOptions<PaymentOptions> options, AppDbContext db)
    {
        _httpClientFactory = httpClientFactory;
        _options = options;
        _db = db;
    }

    public static void Configure(IServiceCollection services)
    {
        services.AddScoped<CleanService>();
    }

    public async Task<string> FetchAsync(Task<string> work)
    {
        using var client = _httpClientFactory.CreateClient("payments");
        return await work;
    }

    public async void OnButtonClicked(object? sender, EventArgs e)
    {
        await Task.CompletedTask;
    }

    public async Task<List<Order>> GetOrdersReadOnlyAsync(IReadOnlyCollection<int> customerIds)
    {
        return await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => customerIds.Contains(o.CustomerId))
            .ToListAsync();
    }
}

public partial class SafeRenameMigration : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(name: "LegacyCode", table: "Orders", newName: "Code");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "AllowedInDown", table: "Orders");
    }
}
