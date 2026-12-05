using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Data;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

public class CourseListView : UserControl
{
    private readonly CourseViewModel _viewModel;
    private ListBox _courseList = null!;
    private DispatcherTimer? _statusTimer;

    public event Action<Course>? CourseSelected;

    public CourseListView(CourseViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CourseViewModel.StatusMessage) && 
                !string.IsNullOrEmpty(_viewModel.StatusMessage))
            {
                _statusTimer?.Stop();
                _statusTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromSeconds(1)
                };
                _statusTimer.Tick += (_, _) =>
                {
                    _viewModel.StatusMessage = string.Empty;
                    _statusTimer.Stop();
                };
                _statusTimer.Start();
            }
        };

        Content = BuildLeftPanel();

        AttachedToVisualTree += async (_, _) => await _viewModel.LoadCoursesAsync();
    }

    private Control BuildLeftPanel()
    {
        var leftGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, Auto, *, Auto"),
            Background = new SolidColorBrush(Color.Parse("#2D2D30"))
        };

        // ── ROW 0: HEADER ──
        var headerStack = new StackPanel
        {
            Margin = new Thickness(16),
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
            Padding = new Thickness(12, 6)
        };

        addButton.Click += async (_, _) =>
        {
            var dialog = new AddCourseDialog();
            var parentWindow = TopLevel.GetTopLevel(this) as Window;
            if (parentWindow == null) return;

            var newCourse = await dialog.ShowDialogAsync(parentWindow);

            if (newCourse != null)
            {
                _viewModel.NewCourseCode = newCourse.Code;
                _viewModel.NewCourseName = newCourse.Name;
                await _viewModel.AddCourseAsync();
            }
        };

        var importButton = new Button
        {
            Content = "Import",
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            Padding = new Thickness(12, 6)
        };

        buttonRow.Children.Add(addButton);
        buttonRow.Children.Add(importButton);
        headerStack.Children.Add(buttonRow);

        Grid.SetRow(headerStack, 0);
        leftGrid.Children.Add(headerStack);

        // ── ROW 1: SEARCH BOX ──
        var searchBox = new TextBox
        {
            PlaceholderText = "Search...",
            Margin = new Thickness(16, 0, 16, 16),
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            PlaceholderForeground = new SolidColorBrush(Color.Parse("#A0A0A0")),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 8)
        };

        Grid.SetRow(searchBox, 1);
        leftGrid.Children.Add(searchBox);

        // ── ROW 2: COURSE LIST ──
        _courseList = new ListBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Margin = new Thickness(8, 0, 8, 0),
            ItemsPanel = new FuncTemplate<Panel>(() => new StackPanel())!
        };

        _courseList.ItemsSource = _viewModel.Courses;

        _courseList.ItemTemplate = new FuncDataTemplate<Course>((course, _) =>
        {
            if (course == null)
                return new Border { Height = 0 };

            var cardGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*, Auto, Auto")
            };

            var infoStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(12, 12, 48, 12)
            };

            infoStack.Children.Add(new TextBlock
            {
                Text = $"{course.Code ?? "?"} | {course.Name ?? "Unknown"}",
                FontWeight = FontWeight.Bold,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap
            });

            Grid.SetColumn(infoStack, 0);
            cardGrid.Children.Add(infoStack);

            // Delete button
            var deleteBtn = new Button
            {
                Content = "⌧",
                Width = 24,
                Height = 24,
                Padding = new Thickness(0),
                Background = new SolidColorBrush(Color.Parse("#FF4C4C")),
                Foreground = new SolidColorBrush(Color.Parse("#f1ecec")),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 8, 8)
            };

            deleteBtn.Click += async (_, e) =>
            {
                e.Handled = true;
                if (course != null)
                    await _viewModel.DeleteCourseAsync(course);
            };

            Grid.SetColumn(deleteBtn, 2);
            cardGrid.Children.Add(deleteBtn);

            // Student button
            var studentBtn = new Button
            {
                Content = "+",
                Width = 24,
                Height = 24,
                Padding = new Thickness(0),
                Background = new SolidColorBrush(Color.Parse("#515a52")),
                Foreground = new SolidColorBrush(Color.Parse("#fbf7f7")),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 8, 8)
            };

            studentBtn.Click += async (_, e) =>
            {
                e.Handled = true;

                var dialog = new StudentManagementDialog(course, _viewModel);
                var parentWindow = TopLevel.GetTopLevel(this) as Window;
                if (parentWindow == null) return;

                var saved = await dialog.ShowDialogAsync(parentWindow);

                if (saved)
                {
                    _viewModel.StatusMessage = $"Students updated for {course.Code}";
                }
            };

            Grid.SetColumn(studentBtn, 1);
            cardGrid.Children.Add(studentBtn);

            // Card button
            var cardButton = new Button
            {
                Height = 70,
                Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(0),
                Margin = new Thickness(0, 0, 0, 8),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch,
                Content = cardGrid
            };

            cardButton.Click += (_, _) =>
            {
                if (course != null)
                {
                    CourseSelected?.Invoke(course);
                    _viewModel.StatusMessage = $"Selected: {course.Code}";
                }
            };

            return cardButton;
        });

       
        searchBox.TextChanged += (_, _) =>
        {
            var query = searchBox.Text?.Trim().ToLowerInvariant() ?? "";

            if (string.IsNullOrEmpty(query))
            {
                _courseList.ItemsSource = _viewModel.Courses;
            }
            else
            {
                _courseList.ItemsSource = _viewModel.Courses
                    .Where(c => c.Code.ToLowerInvariant().Contains(query)
                             || c.Name.ToLowerInvariant().Contains(query))
                    .ToList();
            }
        };
     

        var scroll = new ScrollViewer
        {
            Content = _courseList,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };

        Grid.SetRow(scroll, 2);
        leftGrid.Children.Add(scroll);

        // ── ROW 3: STATUS MESSAGE ──
        var statusMessage = new TextBlock
        {
            Foreground = new SolidColorBrush(Color.Parse("#A0A0A0")),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(16, 8, 16, 16)
        };

        statusMessage.Bind(TextBlock.TextProperty, new Binding(nameof(CourseViewModel.StatusMessage)));

        Grid.SetRow(statusMessage, 3);
        leftGrid.Children.Add(statusMessage);

        return leftGrid;
    }
}