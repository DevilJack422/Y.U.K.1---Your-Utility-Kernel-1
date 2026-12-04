using System.Collections.ObjectModel;
using System.Windows.Controls;
using YUK1.Models;

namespace YUK1.Views.Controls;

public partial class ChatHistoryOverlay : UserControl
{
    public ChatHistoryOverlay()
    {
        InitializeComponent();
    }

    public void BindMessages(ObservableCollection<ChatMessage> messages)
    {
        MessagesItemsControl.ItemsSource = messages;
        messages.CollectionChanged += (_, _) => HistoryScrollViewer.ScrollToEnd();
    }
}
