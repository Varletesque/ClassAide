// SessionView.cs (ready for View team implementation)
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassAideApp.ViewModel;

public class SessionView : UserControl
{
    private readonly CourseViewModel _viewModel;

    public SessionView(CourseViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = _viewModel;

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