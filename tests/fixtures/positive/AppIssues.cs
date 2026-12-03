namespace SampleApp;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Simulates instance methods in application service")]
public class AppIssues
{
    private readonly AppDbContext _dbContext;

    public AppIssues(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public static void Configure(IServiceCollection services)
    {
        services.AddSingleton<AppIssues>();
    }

    public string BlockingCall(Task<string> work)
    {
        return work.Result;
    }

    public async void FireAndForget(int orderId)
    {
        await Task.Delay(orderId);
    }

    public HttpClient CreateClient()
    {
        return new HttpClient();
    }

    public string ReadSetting(IConfiguration configuration)
    {
        return configuration["Payments:ApiKey"];
    }
}
