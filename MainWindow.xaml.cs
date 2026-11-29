using System.ComponentModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace YUK1;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private bool _allowedClose;

    public MainWindow()
    {
        InitializeComponent();
    }

    public void PrepareForShutdown()
    {
        _allowedClose = true;
    }

    public void ToggleVisibility()
    {
        if (!IsVisible)
        {
            Show();
            Activate();
            ChatInputBox.Focus();
            return;
        }
        Hide();


    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowedClose)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }

    private void WidgetRoot_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }
}