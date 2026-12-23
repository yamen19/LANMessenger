using LANMessenger.Server.Data;
using LANMessenger.Server.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LANMessenger.Server.Services;

public sealed class BootstrapAdminInitializer(
    AppDbContext dbContext,
    IConfiguration configuration,
    IPasswordHasher<User> passwordHasher,
    ILogger<BootstrapAdminInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (await dbContext.Users.AnyAsync(cancellationToken))
        {
            logger.LogInformation(
                "Database already contains users; bootstrap admin creation was skipped.");
            return;
        }

        var configuredUsername = configuration["BootstrapAdmin:Username"];
        var configuredPassword = configuration["BootstrapAdmin:Password"];
        var configuredDisplayName = configuration["BootstrapAdmin:DisplayName"];

        if (string.IsNullOrWhiteSpace(configuredUsername) &&
            string.IsNullOrWhiteSpace(configuredPassword))
        {
            throw new InvalidOperationException(
                "Configure BootstrapAdmin:Username and BootstrapAdmin:Password before starting with an empty database.");
        }

        if (string.IsNullOrWhiteSpace(configuredUsername) ||
            string.IsNullOrWhiteSpace(configuredPassword))
        {
            throw new InvalidOperationException(
                "Both BootstrapAdmin:Username and BootstrapAdmin:Password must be configured together.");
        }

        var username = configuredUsername.Trim().ToUpperInvariant();
        if (!System.Text.RegularExpressions.Regex.IsMatch(
                username,
                "^[A-Z0-9._-]{3,32}$"))
        {
            throw new InvalidOperationException(
                "BootstrapAdmin:Username must contain 3 to 32 letters, digits, periods, underscores, or hyphens.");
        }

        if (configuredPassword.Length < 16 || configuredPassword.Length > 128)
        {
            throw new InvalidOperationException(
                "BootstrapAdmin:Password must be between 16 and 128 characters.");
        }

        var displayName = string.IsNullOrWhiteSpace(configuredDisplayName)
            ? username
            : configuredDisplayName.Trim();
        if (displayName.Length > 100)
        {
            throw new InvalidOperationException(
                "BootstrapAdmin:DisplayName cannot exceed 100 characters.");
        }

        var admin = new User
        {
            Username = username,
            DisplayName = displayName,
            Role = "Admin",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        admin.PasswordHash = passwordHasher.HashPassword(admin, configuredPassword);

        dbContext.Users.Add(admin);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Created the initial administrator account {Username}.", username);
    }
}
