
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;

using OnlineShop.Infrastructure.Persistence;

namespace OnlineShop.Infrastructure.Tests.Infrastructure;

public sealed class TestDatabaseFixture : IAsyncDisposable
{
    private readonly string _connectionString;

    private readonly DbContextOptions<OnlineShopDbContext> _options;

    private TestDatabaseFixture(
        string connectionString,
        DbContextOptions<OnlineShopDbContext> options,
        OnlineShopDbContext dbContext)
    {
        _connectionString = connectionString;
        _options = options;
        DbContext = dbContext;
    }

    public OnlineShopDbContext DbContext { get; }

    // Create an independent DbContext for concurrent operations
    public OnlineShopDbContext CreateDbContext()
    {
        return new OnlineShopDbContext(_options);
    }

    // Create a DbContext with custom EF Core interceptors
    public OnlineShopDbContext CreateDbContext(
        params IInterceptor[] interceptors)
    {
        var options = new DbContextOptionsBuilder<OnlineShopDbContext>()
            .UseSqlServer(_connectionString)
            .AddInterceptors(interceptors)
            .Options;

        return new OnlineShopDbContext(options);
    }

    public static async Task<TestDatabaseFixture> CreateAsync()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<TestDatabaseFixture>()
            .Build();

        var connectionString =
            configuration.GetConnectionString("TestConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Test database connection string is not configured.");
        }

        var options = new DbContextOptionsBuilder<OnlineShopDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        var dbContext = new OnlineShopDbContext(options);

        try
        {
            await dbContext.Database.MigrateAsync();

            return new TestDatabaseFixture(
                connectionString,
                options,
                dbContext);
        }
        catch
        {
            await dbContext.DisposeAsync();
            throw;
        }
    }

    public ValueTask DisposeAsync()
    {
        return DbContext.DisposeAsync();
    }
}
