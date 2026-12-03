namespace SampleApp;

public class EfCoreIssues
{
    private readonly AppDbContext _db;

    public EfCoreIssues(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Order>> GetOrdersReadOnlyWithoutTrackingAsync()
    {
        return await _db.Orders.Where(o => o.CustomerId > 0).ToListAsync();
    }

    public async Task LoadOrdersInLoopAsync(IEnumerable<int> customerIds)
    {
        foreach (var id in customerIds)
        {
            var orders = await _db.Orders.Include(o => o.Items).Where(o => o.CustomerId == id).ToListAsync();
        }
    }
}

public partial class DropOldColumnMigration : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "LegacyCode", table: "Orders");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }
}
