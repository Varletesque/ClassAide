using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

public class SessionView : UserControl
{
    public SessionView()
    {
        Content = new TextBlock
        {
            Text = "Select a class from the left to begin",
            Foreground = new SolidColorBrush(Color.Parse("#A0A0A0")),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 16
        };
    }
}