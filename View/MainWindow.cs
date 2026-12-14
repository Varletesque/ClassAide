using Avalonia.Controls;
using Avalonia.Media;
using ClassAideApp.ViewModel;

namespace ClassAideApp.View;

public class MainWindow : Window
{
    public MainWindow(CourseViewModel viewModel)
    {
        DataContext = viewModel;
        Title = "ClassAide";
        Width = 1280;
        Height = 760;
        MinWidth = 1040;
        MinHeight = 620;
        Background = new SolidColorBrush(Color.Parse("#18181B"));

        var rootGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("320,*")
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