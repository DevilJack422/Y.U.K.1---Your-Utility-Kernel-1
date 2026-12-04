using System.Collections.ObjectModel;
using YUK1.Models;

namespace YUK1.Services;

public interface IChatHistoryService
{
    public ObservableCollection<ChatMessage> Messages { get; }
    public void AddMessage(ChatRole role, string content);
    public void Clear();
}
