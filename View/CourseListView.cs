using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

public class CourseListView : UserControl
{
    private readonly CourseViewModel _viewModel;
    private ListBox _courseList = null!;
    private TextBox _searchBox = null!;
    private DispatcherTimer? _statusTimer;

    public event Action<Course>? CourseSelected;

    public CourseListView(CourseViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.Courses.CollectionChanged += (_, _) => ApplyCourseFilter();

        Content = BuildSidebarLayout();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CourseViewModel.StatusMessage)) return;
        if (string.IsNullOrEmpty(_viewModel.StatusMessage)) return;

        _statusTimer?.Stop();
        _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _statusTimer.Tick += (_, _) =>
        {
            _viewModel.StatusMessage = string.Empty;
            _statusTimer.Stop();
        };
        _statusTimer.Start();
    }

    private void ApplyCourseFilter()
    {
        if (_courseList is null) return;

        string query = _searchBox?.Text?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrEmpty(query))
        {
            _courseList.ItemsSource = _viewModel.Courses;
            return;
        }

        _courseList.ItemsSource = _viewModel.Courses
            .Where(c => c.Code.ToLowerInvariant().Contains(query)
                     || c.Name.ToLowerInvariant().Contains(query))
            .ToList();
    }

    private Control BuildSidebarLayout()
    {
        var outerBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#2D2D30")),
            BorderBrush = new SolidColorBrush(Color.Parse("#3A3A3D")),
            BorderThickness = new Thickness(0, 0, 1, 0)
        };

        var leftGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, Auto, *, Auto")
        };

        Control headerSection = BuildHeaderSection();
        Grid.SetRow(headerSection, 0);
        leftGrid.Children.Add(headerSection);

        Control searchSection = BuildSearchBox();
        Grid.SetRow(searchSection, 1);
        leftGrid.Children.Add(searchSection);

        Control listSection = BuildCourseListBox();
        Grid.SetRow(listSection, 2);
        leftGrid.Children.Add(listSection);

        Control statusSection = BuildStatusBar();
        Grid.SetRow(statusSection, 3);
        leftGrid.Children.Add(statusSection);

        outerBorder.Child = leftGrid;
        return outerBorder;
    }

    private Control BuildHeaderSection()
    {
        var headerStack = new StackPanel
        {
            Margin = new Thickness(16, 16, 16, 12),
            Spacing = 12
        };

        headerStack.Children.Add(new TextBlock
        {
            Text = "MY CLASSES",
            FontWeight = FontWeight.Bold,
            FontSize = 18,
            Foreground = Brushes.White
        });

        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8
        };

        var addButton = new Button
        {
            Content = "+ ADD",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(14, 6)
        };
        addButton.Click += async (_, _) => await OpenAddCourseDialogAsync();

        var importButton = new Button
        {
            Content = "Import",
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(14, 6)
        };

        buttonRow.Children.Add(addButton);
        buttonRow.Children.Add(importButton);
        headerStack.Children.Add(buttonRow);

        return headerStack;
    }

    private async System.Threading.Tasks.Task OpenAddCourseDialogAsync()
    {
        var parentWindow = TopLevel.GetTopLevel(this) as Window;
        if (parentWindow is null) return;

        var dialog = new AddCourseDialog();
        Course? newCourse = await dialog.ShowDialogAsync(parentWindow);
        if (newCourse is null) return;

        _viewModel.NewCourseCode = newCourse.Code;
        _viewModel.NewCourseName = newCourse.Name;
        await _viewModel.AddCourseAsync();
    }

    private Control BuildSearchBox()
    {
        _searchBox = new TextBox
        {
            PlaceholderText = "Search classes...",
            Margin = new Thickness(16, 0, 16, 12),
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            PlaceholderForeground = new SolidColorBrush(Color.Parse("#A0A0A0")),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 8)
        };
        _searchBox.TextChanged += (_, _) => ApplyCourseFilter();

        return _searchBox;
    }

    private Control BuildCourseListBox()
    {
        _courseList = new ListBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Margin = new Thickness(12, 0, 12, 0),
            ItemsSource = _viewModel.Courses,
            ItemsPanel = new FuncTemplate<Panel>(() => new StackPanel())!
        };

        // Constrain items to sidebar width so long course names wrap cleanly
        ScrollViewer.SetHorizontalScrollBarVisibility(_courseList, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(_courseList, ScrollBarVisibility.Auto);

        var itemStretchStyle = new Style(x => x.OfType<ListBoxItem>());
        itemStretchStyle.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        itemStretchStyle.Setters.Add(new Setter(PaddingProperty, new Thickness(0)));
        itemStretchStyle.Setters.Add(new Setter(MarginProperty, new Thickness(0)));
        _courseList.Styles.Add(itemStretchStyle);

        _courseList.ItemTemplate = new FuncDataTemplate<Course>((course, _) =>
        {
            if (course is null) return new Border { Height = 0 };
            return BuildCourseCard(course);
        });

        return _courseList;
    }

    private Control BuildCourseCard(Course course)
    {
        var cardGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto"),
            Margin = new Thickness(12, 10)
        };

        var infoStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0),
            Spacing = 2
        };

        infoStack.Children.Add(new TextBlock
        {
            Text = course.Code,
            FontWeight = FontWeight.Bold,
            FontSize = 14,
            Foreground = Brushes.White
        });

        infoStack.Children.Add(new TextBlock
        {
            Text = course.Name,
            FontSize = 13,
            Foreground = new SolidColorBrush(Color.Parse("#D0D0D0")),
            TextWrapping = TextWrapping.Wrap
        });

        Grid.SetColumn(infoStack, 0);
        cardGrid.Children.Add(infoStack);

        var deleteBtn = new Button
        {
            Content = "⌧",
            Width = 26,
            Height = 26,
            Padding = new Thickness(0),
            Background = new SolidColorBrush(Color.Parse("#FF4C4C")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(4),
            VerticalAlignment = VerticalAlignment.Center
        };

        deleteBtn.Click += async (_, e) =>
        {
            e.Handled = true;
            await _viewModel.DeleteCourseAsync(course);
        };

        Grid.SetColumn(deleteBtn, 1);
        cardGrid.Children.Add(deleteBtn);

        var cardButton = new Button
        {
            MinHeight = 64,
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 0, 8),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Content = cardGrid
        };

        cardButton.Click += async (_, _) =>
        {
            _viewModel.SelectedCourse = course;
            CourseSelected?.Invoke(course);
            _viewModel.StatusMessage = $"Selected: {course.Code}";
            
            // WAIT for the background database loads to finish before the UI switches
            await _viewModel.WaitForPendingLoadsAsync(); 
        };

        return cardButton;
    }

    private Control BuildStatusBar()
    {
        var statusMessage = new TextBlock
        {
            Foreground = new SolidColorBrush(Color.Parse("#A0A0A0")),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(16, 8, 16, 16)
        };

        statusMessage.Bind(TextBlock.TextProperty, new Binding(nameof(CourseViewModel.StatusMessage)));
        return statusMessage;
    }
}