
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Infrastructure.Identity;
using OnlineShop.Infrastructure.Persistence;
using OnlineShop.Infrastructure.Tests.Infrastructure;

namespace OnlineShop.Infrastructure.Tests.Identity;

public sealed class UserPasswordManagementServiceTests
{
    [Fact]
    public async Task ChangePassword_WhenSessionRevocationFails_ShouldRollbackPasswordChange()
    {
        // Arrange
        await using var fixture =
            await TestDatabaseFixture.CreateAsync();

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<TestDatabaseFixture>()
            .Build();

        var connectionString =
            configuration.GetConnectionString("TestConnection");

        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        var oldPassword = "OldPassword123";
        var newPassword = "NewPassword123";

        var user = new ApplicationUser
        {
            UserName = $"test-{Guid.NewGuid():N}",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        // Create user and seed an active refresh token
        using (var seedProvider = CreateServiceProvider(connectionString))
        using (var seedScope = seedProvider.CreateScope())
        {
            var userManager =
                seedScope.ServiceProvider.GetRequiredService<
                    UserManager<ApplicationUser>>();

            var dbContext =
                seedScope.ServiceProvider.GetRequiredService<
                    OnlineShopDbContext>();

            var createResult = await userManager.CreateAsync(
                user,
                oldPassword);

            Assert.True(
                createResult.Succeeded,
                string.Join(
                    "; ",
                    createResult.Errors.Select(x => x.Description)));

            var now = DateTime.UtcNow;

            var refreshToken = new RefreshToken(
                user.Id,
                "test-refresh-token-hash",
                Guid.NewGuid(),
                now,
                now.AddDays(7),
                now.AddDays(30));

            dbContext.RefreshTokens.Add(refreshToken);

            await dbContext.SaveChangesAsync();
        }

        try
        {
            // Create a provider with simulated database failure
            var interceptor =
                new FailRefreshTokenUpdateInterceptor();

            using var failingProvider =
                CreateServiceProvider(connectionString, interceptor);

            using var failingScope = failingProvider.CreateScope();

            var passwordService =
                failingScope.ServiceProvider.GetRequiredService<
                    IUserPasswordManagementService>();

            // Act: Change password while session revocation fails
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => passwordService.ChangePasswordAndRevokeSessionsAsync(
                    user.Id,
                    oldPassword,
                    newPassword));

            // Verify persisted state using a fresh DbContext
            using var verificationProvider =
                CreateServiceProvider(connectionString);

            using var verificationScope =
                verificationProvider.CreateScope();

            var verificationUserManager =
                verificationScope.ServiceProvider.GetRequiredService<
                    UserManager<ApplicationUser>>();

            var verificationDbContext =
                verificationScope.ServiceProvider.GetRequiredService<
                    OnlineShopDbContext>();

            var storedUser =
                await verificationUserManager.FindByIdAsync(user.Id);

            Assert.NotNull(storedUser);

            // Old password must remain valid
            Assert.True(
                await verificationUserManager.CheckPasswordAsync(
                    storedUser,
                    oldPassword));

            // New password must not be persisted
            Assert.False(
                await verificationUserManager.CheckPasswordAsync(
                    storedUser,
                    newPassword));

            // Refresh token must remain active
            var storedToken = await verificationDbContext.RefreshTokens
                .SingleAsync(x => x.UserId == user.Id);

            Assert.Null(storedToken.RevokedAtUtc);
        }
        finally
        {
            // Clean up test data
            var storedUser = await fixture.DbContext.Users
                .SingleOrDefaultAsync(x => x.Id == user.Id);

            if (storedUser != null)
            {
                fixture.DbContext.Users.Remove(storedUser);

                await fixture.DbContext.SaveChangesAsync();
            }
        }
    }

    private static ServiceProvider CreateServiceProvider(
        string connectionString,
        IInterceptor? interceptor = null)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddDataProtection();

        services.AddDbContext<OnlineShopDbContext>(options =>
        {
            options.UseSqlServer(connectionString);

            if (interceptor != null)
            {
                options.AddInterceptors(interceptor);
            }
        });

        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;

            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
        })
        .AddEntityFrameworkStores<OnlineShopDbContext>()
        .AddDefaultTokenProviders();

        services.AddScoped<
            IUserPasswordManagementService,
            UserPasswordManagementService>();

        return services.BuildServiceProvider(
            validateScopes: true);
    }


    [Fact]
    public async Task ResetPassword_WhenSessionRevocationFails_ShouldRollbackPasswordReset()
    {
        // Arrange
        await using var fixture =
            await TestDatabaseFixture.CreateAsync();

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<TestDatabaseFixture>()
            .Build();

        var connectionString =
            configuration.GetConnectionString("TestConnection");

        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        var oldPassword = "OldPassword123";
        var newPassword = "NewPassword123";

        var user = new ApplicationUser
        {
            UserName = $"test-{Guid.NewGuid():N}",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        var interceptor = new FailRefreshTokenUpdateInterceptor();

        try
        {
            using (var provider =
                CreateServiceProvider(connectionString!, interceptor))
            using (var scope = provider.CreateScope())
            {
                var userManager =
                    scope.ServiceProvider.GetRequiredService<
                        UserManager<ApplicationUser>>();

                var dbContext =
                    scope.ServiceProvider.GetRequiredService<
                        OnlineShopDbContext>();

                // Create user
                var createResult = await userManager.CreateAsync(
                    user,
                    oldPassword);

                Assert.True(
                    createResult.Succeeded,
                    string.Join(
                        "; ",
                        createResult.Errors.Select(x => x.Description)));

                // Generate reset token using the same Data Protection provider
                var resetToken =
                    await userManager.GeneratePasswordResetTokenAsync(user);

                // Create an active refresh token
                var now = DateTime.UtcNow;

                var refreshToken = new RefreshToken(
                    user.Id,
                    "test-reset-refresh-token-hash",
                    Guid.NewGuid(),
                    now,
                    now.AddDays(7),
                    now.AddDays(30));

                dbContext.RefreshTokens.Add(refreshToken);

                await dbContext.SaveChangesAsync();

                var passwordService =
                    scope.ServiceProvider.GetRequiredService<
                        IUserPasswordManagementService>();

                // Act: Force failure during refresh token revocation
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => passwordService.ResetPasswordAndRevokeSessionsAsync(
                        user.Email!,
                        resetToken,
                        newPassword));
            }

            // Verify persisted state using a fresh DbContext
            using var verificationProvider =
                CreateServiceProvider(connectionString!);

            using var verificationScope =
                verificationProvider.CreateScope();

            var verificationUserManager =
                verificationScope.ServiceProvider.GetRequiredService<
                    UserManager<ApplicationUser>>();

            var verificationDbContext =
                verificationScope.ServiceProvider.GetRequiredService<
                    OnlineShopDbContext>();

            var storedUser =
                await verificationUserManager.FindByIdAsync(user.Id);

            Assert.NotNull(storedUser);

            // Old password must remain valid
            Assert.True(
                await verificationUserManager.CheckPasswordAsync(
                    storedUser,
                    oldPassword));

            // New password must not be persisted
            Assert.False(
                await verificationUserManager.CheckPasswordAsync(
                    storedUser,
                    newPassword));

            // Refresh token must remain active
            var storedToken = await verificationDbContext.RefreshTokens
                .SingleAsync(x => x.UserId == user.Id);

            Assert.Null(storedToken.RevokedAtUtc);
        }
        finally
        {
            var storedUser = await fixture.DbContext.Users
                .SingleOrDefaultAsync(x => x.Id == user.Id);

            if (storedUser != null)
            {
                fixture.DbContext.Users.Remove(storedUser);

                await fixture.DbContext.SaveChangesAsync();
            }
        }
    }
    [Fact]
    public async Task ChangePassword_WhenSuccessful_ShouldChangePasswordAndRevokeAllSessions()
    {
        // Arrange
        await using var fixture =
            await TestDatabaseFixture.CreateAsync();

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<TestDatabaseFixture>()
            .Build();

        var connectionString =
            configuration.GetConnectionString("TestConnection");

        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        var oldPassword = "OldPassword123";
        var newPassword = "NewPassword123";

        var user = new ApplicationUser
        {
            UserName = $"test-{Guid.NewGuid():N}",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        try
        {
            using (var provider = CreateServiceProvider(connectionString!))
            using (var scope = provider.CreateScope())
            {
                var userManager =
                    scope.ServiceProvider.GetRequiredService<
                        UserManager<ApplicationUser>>();

                var dbContext =
                    scope.ServiceProvider.GetRequiredService<
                        OnlineShopDbContext>();

                var createResult = await userManager.CreateAsync(
                    user,
                    oldPassword);

                Assert.True(
                    createResult.Succeeded,
                    string.Join("; ",
                        createResult.Errors.Select(x => x.Description)));

                // Create an active refresh token
                var now = DateTime.UtcNow;

                var refreshToken = new RefreshToken(
                    user.Id,
                    "test-change-success-hash",
                    Guid.NewGuid(),
                    now,
                    now.AddDays(7),
                    now.AddDays(30));

                dbContext.RefreshTokens.Add(refreshToken);

                await dbContext.SaveChangesAsync();

                var passwordService =
                    scope.ServiceProvider.GetRequiredService<
                        IUserPasswordManagementService>();

                // Act
                var result = await passwordService
                    .ChangePasswordAndRevokeSessionsAsync(
                        user.Id,
                        oldPassword,
                        newPassword);

                // Assert operation result
                Assert.True(result.Succeeded);
                Assert.Equal(user.Id, result.UserId);
            }

            // Verify persisted state using a fresh DbContext
            using var verificationProvider =
                CreateServiceProvider(connectionString!);

            using var verificationScope =
                verificationProvider.CreateScope();

            var verificationUserManager =
                verificationScope.ServiceProvider.GetRequiredService<
                    UserManager<ApplicationUser>>();

            var verificationDbContext =
                verificationScope.ServiceProvider.GetRequiredService<
                    OnlineShopDbContext>();

            var storedUser =
                await verificationUserManager.FindByIdAsync(user.Id);

            Assert.NotNull(storedUser);

            // New password must be valid
            Assert.True(
                await verificationUserManager.CheckPasswordAsync(
                    storedUser,
                    newPassword));

            // Old password must no longer be valid
            Assert.False(
                await verificationUserManager.CheckPasswordAsync(
                    storedUser,
                    oldPassword));

            // All refresh tokens must be revoked
            var storedToken = await verificationDbContext.RefreshTokens
                .SingleAsync(x => x.UserId == user.Id);

            Assert.NotNull(storedToken.RevokedAtUtc);
        }
        finally
        {
            var storedUser = await fixture.DbContext.Users
                .SingleOrDefaultAsync(x => x.Id == user.Id);

            if (storedUser != null)
            {
                fixture.DbContext.Users.Remove(storedUser);
                await fixture.DbContext.SaveChangesAsync();
            }
        }
    }

    [Fact]
    public async Task ResetPassword_WhenSuccessful_ShouldResetPasswordAndRevokeAllSessions()
    {
        // Arrange
        await using var fixture =
            await TestDatabaseFixture.CreateAsync();

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<TestDatabaseFixture>()
            .Build();

        var connectionString =
            configuration.GetConnectionString("TestConnection");

        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        var oldPassword = "OldPassword123";
        var newPassword = "NewPassword123";

        var user = new ApplicationUser
        {
            UserName = $"test-{Guid.NewGuid():N}",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        try
        {
            using (var provider = CreateServiceProvider(connectionString!))
            using (var scope = provider.CreateScope())
            {
                var userManager =
                    scope.ServiceProvider.GetRequiredService<
                        UserManager<ApplicationUser>>();

                var dbContext =
                    scope.ServiceProvider.GetRequiredService<
                        OnlineShopDbContext>();

                // Create user
                var createResult = await userManager.CreateAsync(
                    user,
                    oldPassword);

                Assert.True(
                    createResult.Succeeded,
                    string.Join("; ",
                        createResult.Errors.Select(x => x.Description)));

                // Generate reset token
                var resetToken =
                    await userManager.GeneratePasswordResetTokenAsync(user);

                // Create active refresh token
                var now = DateTime.UtcNow;

                var refreshToken = new RefreshToken(
                    user.Id,
                    "test-reset-success-hash",
                    Guid.NewGuid(),
                    now,
                    now.AddDays(7),
                    now.AddDays(30));

                dbContext.RefreshTokens.Add(refreshToken);

                await dbContext.SaveChangesAsync();

                var passwordService =
                    scope.ServiceProvider.GetRequiredService<
                        IUserPasswordManagementService>();

                // Act
                var result = await passwordService
                    .ResetPasswordAndRevokeSessionsAsync(
                        user.Email!,
                        resetToken,
                        newPassword);

                // Assert operation result
                Assert.True(result.Succeeded);
                Assert.Equal(user.Id, result.UserId);
            }

            // Verify persisted state using a fresh DbContext
            using var verificationProvider =
                CreateServiceProvider(connectionString!);

            using var verificationScope =
                verificationProvider.CreateScope();

            var verificationUserManager =
                verificationScope.ServiceProvider.GetRequiredService<
                    UserManager<ApplicationUser>>();

            var verificationDbContext =
                verificationScope.ServiceProvider.GetRequiredService<
                    OnlineShopDbContext>();

            var storedUser =
                await verificationUserManager.FindByIdAsync(user.Id);

            Assert.NotNull(storedUser);

            // New password must be valid
            Assert.True(
                await verificationUserManager.CheckPasswordAsync(
                    storedUser,
                    newPassword));

            // Old password must no longer be valid
            Assert.False(
                await verificationUserManager.CheckPasswordAsync(
                    storedUser,
                    oldPassword));

            // Refresh token must be revoked
            var storedToken = await verificationDbContext.RefreshTokens
                .SingleAsync(x => x.UserId == user.Id);

            Assert.NotNull(storedToken.RevokedAtUtc);
        }
        finally
        {
            var storedUser = await fixture.DbContext.Users
                .SingleOrDefaultAsync(x => x.Id == user.Id);

            if (storedUser != null)
            {
                fixture.DbContext.Users.Remove(storedUser);
                await fixture.DbContext.SaveChangesAsync();
            }
        }
    }

}
