using YUK1.Models;

namespace YUK1.Services;

public interface ICommandSecurityGuard
{
    public bool IsToolAllowed(string toolName);
    public bool RequiresConfirmation(string toolName);
    public string BuildActionSummary(ToolCallRequest request);
    public string ExecuteSafeTool(ToolCallRequest request);
}
