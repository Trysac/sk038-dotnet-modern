namespace SampleApp;

public sealed class AppDbContext
{
    public IQueryable<Order> Orders => throw new NotSupportedException();
}

public sealed class Order
{
    public int CustomerId { get; set; }
    public object? Items { get; set; }
}

[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Stub simulates Microsoft.Extensions.DependencyInjection.IServiceCollection")]
public interface IServiceCollection
{
    void AddSingleton<T>();
    void AddScoped<T>();
}

public interface IConfiguration
{
    string this[string key] { get; }
}

public interface IHttpClientFactory
{
    HttpClient CreateClient(string name);
}

public interface IOptions<out T>
{
    T Value { get; }
}

public abstract class Migration
{
    protected abstract void Up(MigrationBuilder migrationBuilder);
    protected abstract void Down(MigrationBuilder migrationBuilder);
}

public class MigrationBuilder
{
    public virtual void DropColumn(string name, string table) { }
    public virtual void RenameColumn(string name, string table, string newName) { }
}

public static class QueryableExtensions
{
    public static IQueryable<T> AsNoTracking<T>(this IQueryable<T> source) => source;
    public static IQueryable<T> Include<T, TProperty>(this IQueryable<T> source, System.Linq.Expressions.Expression<Func<T, TProperty>> navigationPropertyPath) => source;
    public static Task<List<T>> ToListAsync<T>(this IQueryable<T> source) => Task.FromResult(source.ToList());
}
