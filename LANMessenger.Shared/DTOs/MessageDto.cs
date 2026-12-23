namespace LANMessenger.Shared.DTOs;

public class MessageDto
{
    public Guid SenderUserId { get; set; }

    public string SenderUsername { get; set; } = string.Empty;

    public Guid? RecipientUserId { get; set; }

    public string? RecipientUsername { get; set; }

    public bool IsPrivate { get; set; }

    public string Content { get; set; } = string.Empty;

    public DateTime SentAtUtc { get; set; }
}