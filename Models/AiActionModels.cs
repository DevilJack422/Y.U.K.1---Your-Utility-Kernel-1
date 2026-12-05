namespace YUK1.Models;

public class ToolCallRequest
{
    public string ToolName { get; set; } = string.Empty;
    public string? Argument { get; init; }
}

public class AiReply
{
    public string Text { get; init; } = string.Empty;
    public ToolCallRequest? PendingTool { get; init; }
    public bool IsError { get; init; }
}
