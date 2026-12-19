using Avalonia.Controls;
using ClassAideApp.ViewModel;

namespace ClassAideApp.View;

public class MainWindow : Window
{
    public MainWindow(ClassViewModel viewModel)
    {
        DataContext = viewModel;
        Title = "ClassAide";
        Width = 1280;
        Height = 760;
        MinWidth = 1040;
        MinHeight = 620;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = AppTheme.Brush(AppTheme.Canvas);

        // Hover and pressed feedback for every button that uses a AppTheme class.
        Styles.Add(AppTheme.Create());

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
