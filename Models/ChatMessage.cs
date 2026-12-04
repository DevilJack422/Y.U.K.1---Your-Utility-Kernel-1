namespace YUK1.Models;

public enum ChatRole
{
    User,
    Assistant,
    System
}

public class ChatMessage
{
    public ChatRole Role { get; set; }
    public DateTime Timestamp { get; init; } = DateTime.Now;
    public string Content { get; init; } = string.Empty;
    public string? SenderLabel => Role switch
    {
        ChatRole.User => "YOU",
        ChatRole.Assistant => "YUK1",
        _ => "SYSTEM"
    };
    public string? TimeDisplay => Timestamp.ToString("HH:mm");
}
