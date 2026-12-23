using System.Security.Claims;
using LANMessenger.Server.Data;
using LANMessenger.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LANMessenger.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class UsersController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserSummaryDto>>> GetUsers(
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var currentUserId))
            return Unauthorized();

        var users = await dbContext.Users
            .AsNoTracking()
            .Where(user => user.IsActive && user.Id != currentUserId)
            .OrderBy(user => user.Username)
            .Select(user => new UserSummaryDto
            {
                Id = user.Id,
                Username = user.Username,
                DisplayName = user.DisplayName
            })
            .ToListAsync(cancellationToken);

        return Ok(users);
    }
}
