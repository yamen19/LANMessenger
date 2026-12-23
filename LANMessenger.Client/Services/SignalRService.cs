using LANMessenger.Shared.DTOs;
using Microsoft.AspNetCore.SignalR.Client;

namespace LANMessenger.Client.Services;

public class SignalRService
{
    private HubConnection? _connection;

    public event Action<MessageDto>? MessageReceived;

    public bool IsConnected =>
        _connection?.State == HubConnectionState.Connected;

    public async Task ConnectAsync(string serverUrl, string accessToken)
    {
        if (IsConnected)
            return;

        if (string.IsNullOrWhiteSpace(accessToken))
            throw new ArgumentException("An access token is required.", nameof(accessToken));

        var connection = new HubConnectionBuilder()
            .WithUrl(serverUrl, options =>
            {
                options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken);
            })
            .WithAutomaticReconnect()
            .Build();

        connection.On<MessageDto>(
            "ReceiveMessage",
            message => MessageReceived?.Invoke(message));

        _connection = connection;
        try
        {
            await connection.StartAsync();
        }
        catch
        {
            await connection.DisposeAsync();
            _connection = null;
            throw;
        }
    }

    public async Task SendMessageAsync(string content)
    {
        if (!IsConnected)
            throw new InvalidOperationException(
                "Not connected to server.");

        await _connection!.InvokeAsync(
            "SendMessage",
            content);
    }

    public async Task SendPrivateMessageAsync(
        Guid recipientUserId,
        string content)
    {
        if (!IsConnected)
            throw new InvalidOperationException(
                "Not connected to server.");

        await _connection!.InvokeAsync(
            "SendPrivateMessage",
            recipientUserId,
            content);
    }

    public async Task DisconnectAsync()
    {
        if (_connection != null)
        {
            await _connection.StopAsync();
            await _connection.DisposeAsync();

            _connection = null;
        }
    }
}