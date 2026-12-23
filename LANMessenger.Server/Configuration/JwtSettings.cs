using System.Text;

namespace LANMessenger.Server.Configuration;

public sealed class JwtSettings
{
    public required string Issuer { get; init; }

    public required string Audience { get; init; }

    public required string SigningKey { get; init; }

    public required int AccessTokenMinutes { get; init; }

    public static JwtSettings FromConfiguration(IConfiguration configuration)
    {
        var signingKey = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(signingKey) ||
            Encoding.UTF8.GetByteCount(signingKey) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey must be configured with at least 32 bytes of secret material.");
        }

        var tokenMinutes = configuration.GetValue<int?>("Jwt:AccessTokenMinutes") ?? 60;
        if (tokenMinutes is < 5 or > 1440)
        {
            throw new InvalidOperationException(
                "Jwt:AccessTokenMinutes must be between 5 and 1440.");
        }

        return new JwtSettings
        {
            Issuer = configuration["Jwt:Issuer"] ?? "LANMessenger",
            Audience = configuration["Jwt:Audience"] ?? "LANMessenger.Client",
            SigningKey = signingKey,
            AccessTokenMinutes = tokenMinutes
        };
    }
}
