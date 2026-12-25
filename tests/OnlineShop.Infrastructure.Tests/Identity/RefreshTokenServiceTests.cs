using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using OnlineShop.Infrastructure.Identity;
using OnlineShop.Infrastructure.Tests.Infrastructure;
using OnlineShop.Application.Abstractions.Identity;

namespace OnlineShop.Infrastructure.Tests.Identity;

public sealed class RefreshTokenServiceTests
{
    [Fact]
    public async Task CreateAsync_ShouldSaveHashedToken_AndReturnActiveToken()
    {
        // Arrange
        await using var fixture =
            await TestDatabaseFixture.CreateAsync();

        var dbContext = fixture.DbContext;

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"test-{Guid.NewGuid():N}",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        var options = Options.Create(new RefreshTokenOptions
        {
            IdleLifetimeDays = 7,
            AbsoluteLifetimeDays = 30
        });

        var service = new RefreshTokenService(
            dbContext,
            options);

        try
        {
            // Act
            var result = await service.CreateAsync(
                user.Id,
                user.SecurityStamp!);

            var storedToken = await dbContext.RefreshTokens
                .SingleAsync(x => x.UserId == user.Id);

            // Assert
            Assert.NotNull(result.RefreshToken);

            // Raw token must not be stored in database
            Assert.NotEqual(
                result.RefreshToken,
                storedToken.TokenHash);

            Assert.Equal(user.Id, storedToken.UserId);

            Assert.True(
                storedToken.IsActiveAt(DateTime.UtcNow));

            Assert.True(
                result.ExpiresAtUtc < result.FamilyExpiresAtUtc);

            Assert.Equal(
                storedToken.ExpiresAtUtc,
                result.ExpiresAtUtc);

            Assert.Equal(
                storedToken.FamilyExpiresAtUtc,
                result.FamilyExpiresAtUtc);
        }
        finally
        {
            // Clean up test user and its refresh tokens
            dbContext.Users.Remove(user);
            await dbContext.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task RotateAsync_ShouldRevokeOldToken_AndCreateReplacementToken()
    {
        // Arrange
        await using var fixture =
            await TestDatabaseFixture.CreateAsync();

        var dbContext = fixture.DbContext;

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"test-{Guid.NewGuid():N}",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        var options = Options.Create(new RefreshTokenOptions
        {
            IdleLifetimeDays = 7,
            AbsoluteLifetimeDays = 30
        });

        var service = new RefreshTokenService(
            dbContext,
            options);

        try
        {
            // Create initial refresh token
            var initialToken = await service.CreateAsync(
                user.Id,
                user.SecurityStamp!);

            // Act
            var rotationResult = await service.RotateAsync(
                initialToken.RefreshToken);

            // Assert rotation result
            Assert.True(rotationResult.Succeeded);
            Assert.Equal(user.Id, rotationResult.UserId);
            Assert.NotNull(rotationResult.RefreshToken);

            Assert.NotEqual(
                initialToken.RefreshToken,
                rotationResult.RefreshToken);

            Assert.Equal(
                RefreshTokenFailureReason.None,
                rotationResult.FailureReason);

            // Read actual database state
            var storedTokens = await dbContext.RefreshTokens
                .AsNoTracking()
                .Where(x => x.UserId == user.Id)
                .ToListAsync();

            Assert.Equal(2, storedTokens.Count);

            var oldToken = Assert.Single(
                storedTokens,
                x => x.RevokedAtUtc != null);

            var newToken = Assert.Single(
                storedTokens,
                x => x.RevokedAtUtc == null);

            // Both tokens must belong to the same family
            Assert.Equal(
                oldToken.TokenFamilyId,
                newToken.TokenFamilyId);

            // Old token must point to its replacement
            Assert.Equal(
                newToken.TokenHash,
                oldToken.ReplacedByTokenHash);

            // New token must be active
            Assert.True(
                newToken.IsActiveAt(DateTime.UtcNow));

            // Raw token must not be stored in database
            Assert.NotEqual(
                rotationResult.RefreshToken,
                newToken.TokenHash);
        }
        finally
        {
            dbContext.Users.Remove(user);
            await dbContext.SaveChangesAsync();
        }
    }
    [Fact]
    public async Task RotateAsync_WhenOldTokenIsReused_ShouldRevokeEntireTokenFamily()
    {
        // Arrange
        await using var fixture =
            await TestDatabaseFixture.CreateAsync();

        var dbContext = fixture.DbContext;

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"test-{Guid.NewGuid():N}",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        var options = Options.Create(new RefreshTokenOptions
        {
            IdleLifetimeDays = 7,
            AbsoluteLifetimeDays = 30
        });

        var service = new RefreshTokenService(
            dbContext,
            options);

        try
        {
            // Create initial token
            var initialToken = await service.CreateAsync(
                user.Id,
                user.SecurityStamp!);

            // Rotate initial token
            var rotationResult = await service.RotateAsync(
                initialToken.RefreshToken);

            Assert.True(rotationResult.Succeeded);
            Assert.NotNull(rotationResult.RefreshToken);

            // Act: Reuse the old token
            var reuseResult = await service.RotateAsync(
                initialToken.RefreshToken);

            // Assert reuse detection
            Assert.False(reuseResult.Succeeded);

            Assert.Equal(
                RefreshTokenFailureReason.ReuseDetected,
                reuseResult.FailureReason);

            // Read actual database state
            var storedTokens = await dbContext.RefreshTokens
                .AsNoTracking()
                .Where(x => x.UserId == user.Id)
                .ToListAsync();

            Assert.Equal(2, storedTokens.Count);

            // All tokens in the family must be revoked
            Assert.All(
                storedTokens,
                token => Assert.NotNull(token.RevokedAtUtc));

            // Both tokens must belong to the same family
            Assert.Equal(
                storedTokens[0].TokenFamilyId,
                storedTokens[1].TokenFamilyId);

            // Exactly one token must have a replacement
            var replacedToken = Assert.Single(
                storedTokens,
                token => token.ReplacedByTokenHash != null);

            var replacementToken = Assert.Single(
                storedTokens,
                token => token.RevokedAtUtc != null &&
                         token.ReplacedByTokenHash == null);

            Assert.Equal(
                replacementToken.TokenHash,
                replacedToken.ReplacedByTokenHash);
        }
        finally
        {
            dbContext.Users.Remove(user);
            await dbContext.SaveChangesAsync();
        }
    }
    [Fact]
    public async Task RotateAsync_WhenSameTokenIsUsedConcurrently_ShouldRevokeTokenFamily()
    {
        // Arrange
        await using var fixture =
            await TestDatabaseFixture.CreateAsync();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"test-{Guid.NewGuid():N}",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        var dbContext = fixture.DbContext;

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        var options = Options.Create(new RefreshTokenOptions
        {
            IdleLifetimeDays = 7,
            AbsoluteLifetimeDays = 30
        });

        try
        {
            var initialService = new RefreshTokenService(
                dbContext,
                options);

            var initialToken = await initialService.CreateAsync(
                user.Id,
                user.SecurityStamp!);

            // Create independent DbContexts
            await using var firstContext = fixture.CreateDbContext();
            await using var secondContext = fixture.CreateDbContext();

            var firstService = new RefreshTokenService(
                firstContext,
                options);

            var secondService = new RefreshTokenService(
                secondContext,
                options);

            // Act: Rotate the same token concurrently
            var results = await Task.WhenAll(
                firstService.RotateAsync(initialToken.RefreshToken),
                secondService.RotateAsync(initialToken.RefreshToken));

            // Assert
            Assert.Single(
                results,
                result => result.Succeeded);

            Assert.Single(
                results,
                result => result.FailureReason ==
                          RefreshTokenFailureReason.ReuseDetected);

            // Read final database state
            var storedTokens = await dbContext.RefreshTokens
                .AsNoTracking()
                .Where(x => x.UserId == user.Id)
                .ToListAsync();

            // Initial token and its replacement must both exist
            Assert.Equal(2, storedTokens.Count);

            // Entire token family must be revoked
            Assert.All(
                storedTokens,
                token => Assert.NotNull(token.RevokedAtUtc));

            Assert.Equal(
                storedTokens[0].TokenFamilyId,
                storedTokens[1].TokenFamilyId);
        }
        finally
        {
            dbContext.Users.Remove(user);
            await dbContext.SaveChangesAsync();
        }
    }
    [Fact]
    public async Task RotateAsync_WhenConcurrentWithRevokeAll_ShouldLeaveNoActiveTokens()
    {
        // Arrange
        await using var fixture =
            await TestDatabaseFixture.CreateAsync();

        var dbContext = fixture.DbContext;

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"test-{Guid.NewGuid():N}",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        var options = Options.Create(new RefreshTokenOptions
        {
            IdleLifetimeDays = 7,
            AbsoluteLifetimeDays = 30
        });

        try
        {
            // Create initial token
            var initialService = new RefreshTokenService(
                dbContext,
                options);

            var initialToken = await initialService.CreateAsync(
                user.Id,
                user.SecurityStamp!);

            // Create independent DbContexts
            await using var rotateContext = fixture.CreateDbContext();
            await using var revokeContext = fixture.CreateDbContext();

            var rotateService = new RefreshTokenService(
                rotateContext,
                options);

            var revokeService = new RefreshTokenService(
                revokeContext,
                options);

            // Act: Rotate and revoke all concurrently
            var rotationTask = rotateService.RotateAsync(
                initialToken.RefreshToken);

            var revokeTask = revokeService.RevokeAllForUserAsync(
                user.Id);

            await Task.WhenAll(rotationTask, revokeTask);

            var rotationResult = await rotationTask;
            var revokedCount = await revokeTask;

            // Assert
            Assert.True(
                revokedCount >= 1);

            // Rotation can succeed before RevokeAll,
            // or fail because the old token was already revoked.
            Assert.True(
                rotationResult.Succeeded ||
                rotationResult.FailureReason == RefreshTokenFailureReason.Revoked);

            // Read final database state
            var storedTokens = await dbContext.RefreshTokens
                .AsNoTracking()
                .Where(x => x.UserId == user.Id)
                .ToListAsync();

            Assert.NotEmpty(storedTokens);

            // No active refresh tokens must remain
            Assert.DoesNotContain(
                storedTokens,
                token => token.RevokedAtUtc == null);
        }
        finally
        {
            dbContext.Users.Remove(user);
            await dbContext.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task CreateAsync_WhenSecurityStampHasChanged_ShouldRejectOldAuthentication()
    {
        // Arrange
        await using var fixture =
            await TestDatabaseFixture.CreateAsync();

        var dbContext = fixture.DbContext;

        var initialSecurityStamp = Guid.NewGuid().ToString();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"test-{Guid.NewGuid():N}",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            SecurityStamp = initialSecurityStamp
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        var options = Options.Create(new RefreshTokenOptions
        {
            IdleLifetimeDays = 7,
            AbsoluteLifetimeDays = 30
        });

        var service = new RefreshTokenService(
            dbContext,
            options);

        try
        {
            // Simulate a password change and new security stamp
            var newSecurityStamp = Guid.NewGuid().ToString();

            await dbContext.Users
                .Where(x => x.Id == user.Id)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        x => x.SecurityStamp,
                        newSecurityStamp));

            // Act & Assert: Old authentication must be rejected
            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => service.CreateAsync(
                    user.Id,
                    initialSecurityStamp));

            // No refresh token should have been created
            var tokenCount = await dbContext.RefreshTokens
                .CountAsync(x => x.UserId == user.Id);

            Assert.Equal(0, tokenCount);

            // A new authentication with the latest stamp should succeed
            var newToken = await service.CreateAsync(
                user.Id,
                newSecurityStamp);

            Assert.NotNull(newToken.RefreshToken);

            var finalTokenCount = await dbContext.RefreshTokens
                .CountAsync(x => x.UserId == user.Id);

            Assert.Equal(1, finalTokenCount);
        }
        finally
        {
            dbContext.Users.Remove(user);
            await dbContext.SaveChangesAsync();
        }
    }
    [Fact]
    public async Task RevokeAllForUserAsync_ShouldRevokeAllUserTokens_WithoutAffectingOtherUsers()
    {
        // Arrange
        await using var fixture =
            await TestDatabaseFixture.CreateAsync();

        var dbContext = fixture.DbContext;

        var userA = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"test-{Guid.NewGuid():N}",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        var userB = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"test-{Guid.NewGuid():N}",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        dbContext.Users.AddRange(userA, userB);
        await dbContext.SaveChangesAsync();

        var options = Options.Create(new RefreshTokenOptions
        {
            IdleLifetimeDays = 7,
            AbsoluteLifetimeDays = 30
        });

        var service = new RefreshTokenService(
            dbContext,
            options);

        try
        {
            // Create two independent token families for user A
            await service.CreateAsync(userA.Id, userA.SecurityStamp!);
            await service.CreateAsync(userA.Id, userA.SecurityStamp!);

            // Create one token family for user B
            await service.CreateAsync(userB.Id, userB.SecurityStamp!);

            // Act
            var revokedCount = await service.RevokeAllForUserAsync(
                userA.Id);

            // Assert
            Assert.Equal(2, revokedCount);

            var userATokens = await dbContext.RefreshTokens
                .AsNoTracking()
                .Where(x => x.UserId == userA.Id)
                .ToListAsync();

            var userBTokens = await dbContext.RefreshTokens
                .AsNoTracking()
                .Where(x => x.UserId == userB.Id)
                .ToListAsync();

            Assert.Equal(2, userATokens.Count);
            Assert.All(
                userATokens,
                token => Assert.NotNull(token.RevokedAtUtc));

            var userBToken = Assert.Single(userBTokens);

            Assert.Null(userBToken.RevokedAtUtc);

            Assert.True(
                userBToken.IsActiveAt(DateTime.UtcNow));
        }
        finally
        {
            dbContext.Users.RemoveRange(userA, userB);
            await dbContext.SaveChangesAsync();
        }
    }
}