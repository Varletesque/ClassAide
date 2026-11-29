using Avalonia.Controls;
using Avalonia.Media;
using ClassAideApp.ViewModel;

public class MainWindow : Window
{
    public MainWindow(CourseViewModel viewModel)
    {
        Title = "ClassAide";
        Width = 1200;
        Height = 650;
        Background = new SolidColorBrush(Color.Parse("#1E1E1E"));

        // Split the screen: 300px Left, Remaining Right
        var rootGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("300,*")
        };

        // 1. Add the Left View
        var courseListView = new CourseListView(viewModel);
        Grid.SetColumn(courseListView, 0);
        rootGrid.Children.Add(courseListView);

        // 2. Add the Right View
        var sessionView = new SessionView();
        Grid.SetColumn(sessionView, 1);
        rootGrid.Children.Add(sessionView);

        Content = rootGrid;
    }
}