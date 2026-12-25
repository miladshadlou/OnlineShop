using Microsoft.EntityFrameworkCore;
using OnlineShop.Infrastructure.Tests.Infrastructure;

namespace OnlineShop.Infrastructure.Tests.Identity;

public sealed class RefreshTokenServiceDatabaseTests
{
    [Fact]
    public async Task Database_ShouldConnect_AndApplyMigrations()
    {
        // Arrange
        await using var fixture =
            await TestDatabaseFixture.CreateAsync();

        var dbContext = fixture.DbContext;

        // Act
        var canConnect = await dbContext.Database.CanConnectAsync();

        var appliedMigrations =
            await dbContext.Database.GetAppliedMigrationsAsync();

        // Assert
        Assert.True(canConnect);

        Assert.Contains(
            appliedMigrations,
            migration => migration.EndsWith(
                "_AddRefreshTokens",
                StringComparison.Ordinal));
    }
}