using Avalonia.Controls;
using Avalonia.Media;
using ClassAideApp.ViewModel;

public class MainWindow : Window
{
    public MainWindow(CourseViewModel viewModel)
    {
        DataContext = viewModel;
        Title = "ClassAide";
        Width = 1280;
        Height = 720;
        MinWidth = 1040;
        MinHeight = 600;
        Background = new SolidColorBrush(Color.Parse("#1E1E1E"));

        var rootGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("360,*")
        };

        var courseListView = new CourseListView(viewModel);
        Grid.SetColumn(courseListView, 0);
        rootGrid.Children.Add(courseListView);

        var sessionView = new SessionView(viewModel);
        Grid.SetColumn(sessionView, 1);
        rootGrid.Children.Add(sessionView);

        Content = rootGrid;
    }
}