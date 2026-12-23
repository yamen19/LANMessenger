using System.Security.Claims;
using LANMessenger.Server.Data;
using LANMessenger.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace LANMessenger.Server.Hubs;

[Authorize]
public class ChatHub(AppDbContext dbContext) : Hub
{
    public override async Task OnConnectedAsync()
    {
        Console.WriteLine(
            $"Authenticated user connected: {Context.UserIdentifier}");

        await base.OnConnectedAsync();
    }

    public async Task SendMessage(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return;

        var sender = await GetSenderAsync();
        var message = new MessageDto
        {
            SenderUserId = sender.Id,
            SenderUsername = sender.Username,
            Content = content.Trim(),
            SentAtUtc = DateTime.UtcNow
        };

        await Clients.All.SendAsync(
            "ReceiveMessage",
            message);
    }

    public async Task SendPrivateMessage(Guid recipientUserId, string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return;

        if (recipientUserId == Guid.Empty)
            throw new HubException("A valid recipient is required.");

        var sender = await GetSenderAsync();
        if (recipientUserId == sender.Id)
            throw new HubException("You cannot send a private message to yourself.");

        var recipient = await dbContext.Users
            .Where(user => user.Id == recipientUserId && user.IsActive)
            .Select(user => new { user.Id, user.Username })
            .SingleOrDefaultAsync(Context.ConnectionAborted);
        if (recipient is null)
            throw new HubException("The selected recipient is unavailable.");

        var message = new MessageDto
        {
            SenderUserId = sender.Id,
            SenderUsername = sender.Username,
            RecipientUserId = recipient.Id,
            RecipientUsername = recipient.Username,
            IsPrivate = true,
            Content = content.Trim(),
            SentAtUtc = DateTime.UtcNow
        };

        await Clients.Users(sender.Id.ToString(), recipient.Id.ToString())
            .SendAsync("ReceiveMessage", message, Context.ConnectionAborted);
    }

    public override async Task OnDisconnectedAsync(
        Exception? exception)
    {
        Console.WriteLine(
            $"Authenticated user disconnected: {Context.UserIdentifier}");

        await base.OnDisconnectedAsync(exception);
    }

    private async Task<(Guid Id, string Username)> GetSenderAsync()
    {
        var userIdValue = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        var username = Context.User?.Identity?.Name;
        if (!Guid.TryParse(userIdValue, out var userId) ||
            string.IsNullOrWhiteSpace(username))
        {
            throw new HubException("Authenticated user identity is missing.");
        }

        var isActive = await dbContext.Users.AnyAsync(
            user => user.Id == userId && user.IsActive,
            Context.ConnectionAborted);
        if (!isActive)
            throw new HubException("The authenticated account is unavailable.");

        return (userId, username);
    }
}