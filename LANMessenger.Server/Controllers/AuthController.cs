using LANMessenger.Server.Data;
using LANMessenger.Server.Entities;
using LANMessenger.Server.Services;
using LANMessenger.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LANMessenger.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public sealed class AuthController(
    AppDbContext dbContext,
    IPasswordHasher<User> passwordHasher,
    AuthTokenService tokenService) : ControllerBase
{
    private static readonly User DummyUser = new();
    private static readonly string DummyPasswordHash =
        new PasswordHasher<User>().HashPassword(DummyUser, Guid.NewGuid().ToString("N"));

    [HttpPost("register")]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var username = NormalizeUsername(request.Username);
        if (await dbContext.Users.AnyAsync(
                user => user.Username == username,
                cancellationToken))
        {
            return Conflict(new { message = "Username is already in use." });
        }

        var user = new User
        {
            Username = username,
            DisplayName = request.DisplayName.Trim(),
            Role = "User",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        dbContext.Users.Add(user);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (await dbContext.Users.AnyAsync(
                    existingUser => existingUser.Username == username,
                    cancellationToken))
            {
                return Conflict(new { message = "Username is already in use." });
            }

            throw;
        }

        return StatusCode(StatusCodes.Status201Created, new
        {
            user.Id,
            user.Username,
            user.DisplayName,
            user.Role
        });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var username = NormalizeUsername(request.Username);
        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Username == username,
            cancellationToken);

        if (user is null)
        {
            passwordHasher.VerifyHashedPassword(
                DummyUser,
                DummyPasswordHash,
                request.Password);
            return Unauthorized(new { message = "Invalid username or password." });
        }

        if (!user.IsActive)
        {
            return Unauthorized(new { message = "Invalid username or password." });
        }

        var verification = passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { message = "Invalid username or password." });
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return Ok(tokenService.CreateToken(user));
    }

    private static string NormalizeUsername(string username) =>
        username.Trim().ToUpperInvariant();
}
