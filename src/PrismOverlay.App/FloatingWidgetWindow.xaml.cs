using System.Windows;
using System.Windows.Input;

namespace PrismOverlay.App;

public partial class FloatingWidgetWindow : Window
{
    public FloatingWidgetWindow(string title, UIElement content)
    {
        InitializeComponent();
        TitleText.Text = title;
        BodyHost.Content = content;
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void PinBtn_Click(object sender, RoutedEventArgs e) => Topmost = !Topmost;

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();
}
