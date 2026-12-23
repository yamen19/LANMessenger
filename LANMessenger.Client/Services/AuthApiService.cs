using System.Net.Http.Headers;
using System.Net.Http.Json;
using LANMessenger.Shared.DTOs;

namespace LANMessenger.Client.Services;

public sealed class AuthApiService(string serverBaseUrl)
{
    private readonly HttpClient _httpClient = new()
    {
        BaseAddress = new Uri(serverBaseUrl.TrimEnd('/') + "/")
    };

    public async Task RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "api/auth/register",
            request,
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "api/auth/login",
            new LoginRequest { Username = username, Password = password },
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<AuthResponse>(
                   cancellationToken: cancellationToken)
               ?? throw new InvalidDataException(
                   "The authentication server returned an empty response.");
    }

    public async Task<IReadOnlyList<UserSummaryDto>> GetUsersAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/users");
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<List<UserSummaryDto>>(
                   cancellationToken: cancellationToken)
               ?? throw new InvalidDataException(
                   "The user list endpoint returned an empty response.");
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new HttpRequestException(
            $"Authentication request failed with status {(int)response.StatusCode}: {responseBody}",
            null,
            response.StatusCode);
    }
}
