using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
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

        // Logo in the title bar and taskbar
        Icon = new WindowIcon(
            AssetLoader.Open(new Uri("avares://ClassAideApp/Assets/classaide_icon.png")));

        // Hover and pressed feedback for every button that uses a AppTheme class.
        Styles.Add(AppTheme.Create());

        // Logo
        var logo = new Image
        {
            Source = new Bitmap(AssetLoader.Open(
                new Uri("avares://ClassAideApp/Assets/classaide_icon.png"))),
            Height = 28,
            Stretch = Stretch.Uniform,
            VerticalAlignment = VerticalAlignment.Center
        };

        var brandName = new TextBlock
        {
            Text = "ClassAide",
            FontWeight = FontWeight.Bold,
            FontSize = 15,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = AppTheme.Brush(AppTheme.Ink)
        };

        var brandRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Margin = new Thickness(16, 8)
        };
        brandRow.Children.Add(logo);
        brandRow.Children.Add(brandName);

        var topBar = new Border
        {
            Background = AppTheme.Brush(AppTheme.Surface),
            BorderBrush = AppTheme.Brush(AppTheme.Line),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = brandRow
        };

        // Sidebar + session view
        var contentGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("320,*")
        };

        var courseListView = new CourseListView(viewModel);
        Grid.SetColumn(courseListView, 0);
        contentGrid.Children.Add(courseListView);

        var sessionView = new SessionView(viewModel);
        Grid.SetColumn(sessionView, 1);
        contentGrid.Children.Add(sessionView);

        // Top bar on row 0, content on row 1
        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*")
        };
        Grid.SetRow(topBar, 0);
        Grid.SetRow(contentGrid, 1);
        rootGrid.Children.Add(topBar);
        rootGrid.Children.Add(contentGrid);

        Content = rootGrid;
    }
}