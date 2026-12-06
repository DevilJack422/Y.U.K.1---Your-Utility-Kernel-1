using YUK1.Models;

namespace YUK1.Services;

public interface IOllamaClient : IDisposable
{
    public Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default);
    public Task<AiReply> SendChatAsync(IReadOnlyList<ChatMessage> history, CancellationToken cancellationToken = default);
}
