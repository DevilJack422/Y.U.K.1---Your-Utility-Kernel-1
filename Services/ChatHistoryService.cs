using System.Collections.ObjectModel;
using YUK1.Constants;
using YUK1.Models;

namespace YUK1.Services;

public class ChatHistoryService : IChatHistoryService
{
    public ObservableCollection<ChatMessage> Messages { get; } = new();

    public void AddMessage(ChatRole role, string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return;

        if (Messages.Count >= AppConstants.Chat.MaxHistoryMessages) Messages.RemoveAt(0);
        
        var newChat = new ChatMessage
        {
            Role = role,
            Content = content.Trim(),
            Timestamp = DateTime.Now
        };
        Messages.Add(newChat);
    }

    public void Clear()
    {
        Messages.Clear();
    }
}
