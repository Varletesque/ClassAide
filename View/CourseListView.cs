using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

namespace ClassAideApp.View;

public class CourseListView : UserControl
{
    private readonly CourseViewModel _viewModel;
    private ListBox _courseList = null!;
    private TextBox _searchBox = null!;

    public event Action<Course>? CourseSelected;

    public CourseListView(CourseViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.Courses.CollectionChanged += (_, _) => Dispatcher.UIThread.Post(ApplyCourseFilter);

        this.DetachedFromVisualTree += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        };

        Content = BuildSidebarLayout();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CourseViewModel.SelectedCourse))
        {
            Dispatcher.UIThread.Post(ApplyCourseFilter);
        }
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
            Background = new SolidColorBrush(Color.Parse("#222226")),
            BorderBrush = new SolidColorBrush(Color.Parse("#323238")),
            BorderThickness = new Thickness(0, 0, 1, 0)
        };

        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, Auto, *")
        };

        Control headerSection = BuildHeaderSection();
        Grid.SetRow(headerSection, 0);
        rootGrid.Children.Add(headerSection);

        Control searchSection = BuildSearchBox();
        Grid.SetRow(searchSection, 1);
        rootGrid.Children.Add(searchSection);

        Control listSection = BuildCourseListBox();
        Grid.SetRow(listSection, 2);
        rootGrid.Children.Add(listSection);

        outerBorder.Child = rootGrid;
        return outerBorder;
    }

    private Control BuildHeaderSection()
    {
        var headerStack = new StackPanel
        {
            Margin = new Thickness(16, 18, 16, 12),
            Spacing = 12
        };

        headerStack.Children.Add(new TextBlock
        {
            Text = "MY CLASSES",
            FontWeight = FontWeight.Bold,
            FontSize = 16,
            LetterSpacing = 0.5,
            Foreground = Brushes.White
        });

        var buttonGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, *"),
            ColumnSpacing = 8
        };

        var addButton = new Button
        {
            Content = "+ ADD",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 8),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        addButton.Click += async (_, _) => await OpenAddCourseDialogAsync();

        var importButton = new Button
        {
            Content = "Import",
            Background = new SolidColorBrush(Color.Parse("#34343A")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 8),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        importButton.Click += async (_, _) => await ImportRosterCsvAsync();

        Grid.SetColumn(addButton, 0);
        Grid.SetColumn(importButton, 1);
        buttonGrid.Children.Add(addButton);
        buttonGrid.Children.Add(importButton);

        headerStack.Children.Add(buttonGrid);
        return headerStack;
    }

    private async Task OpenAddCourseDialogAsync()
    {
        var parentWindow = TopLevel.GetTopLevel(this) as Window;
        if (parentWindow is null) return;

        var dialog = new AddCourseDialog();
        Course? newCourse = await dialog.ShowDialogAsync(parentWindow);
        if (newCourse is null) return;

        try
        {
            _viewModel.NewCourseCode = newCourse.Code;
            _viewModel.NewCourseName = newCourse.Name;
            await _viewModel.AddCourseAsync();
        }
        catch (Exception ex)
        {
            _viewModel.StatusMessage = $"Could not add course: {ex.Message}";
        }
    }

    private async Task ImportRosterCsvAsync()
    {
        var parentWindow = TopLevel.GetTopLevel(this) as Window;
        if (parentWindow is null) return;

        var files = await parentWindow.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import Student Roster (.csv or .txt)",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Roster Files") { Patterns = new[] { "*.csv", "*.txt" } }
            }
        });

        var file = files.FirstOrDefault();
        if (file is null) return;

        try
        {
            var dialog = new AddCourseDialog();
            var courseInfo = await dialog.ShowDialogAsync(parentWindow);
            if (courseInfo is null) return;

            _viewModel.NewCourseCode = courseInfo.Code;
            _viewModel.NewCourseName = courseInfo.Name;
            await _viewModel.AddCourseAsync();

            var createdCourse = _viewModel.Courses.FirstOrDefault(c =>
                string.Equals(c.Code, courseInfo.Code, StringComparison.OrdinalIgnoreCase)) ?? _viewModel.SelectedCourse;

            if (createdCourse is null) return;

            _viewModel.SelectedCourse = createdCourse;
            await _viewModel.WaitForPendingLoadsAsync();

            await using var stream = await file.OpenReadAsync();
            using var reader = new StreamReader(stream);
            int addedCount = 0;

            while (await reader.ReadLineAsync() is { } line)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var parts = line.Split(',').Select(p => p.Trim()).ToArray();
                if (parts.Length < 2) continue;

                _viewModel.NewStudentNumber = parts[0];
                _viewModel.NewLastName = parts[1];
                _viewModel.NewFirstName = parts.Length > 2 ? parts[2] : string.Empty;
                _viewModel.NewMiddleName = parts.Length > 3 ? parts[3] : string.Empty;

                await _viewModel.AddStudentAsync();
                addedCount++;
            }

            _viewModel.StatusMessage = $"Imported {addedCount} student(s) into {createdCourse.Code}";
        }
        catch (Exception ex)
        {
            _viewModel.StatusMessage = $"Import failed: {ex.Message}";
        }
    }

    private Control BuildSearchBox()
    {
        _searchBox = new TextBox
        {
            PlaceholderText = "Search...",
            Margin = new Thickness(16, 0, 16, 12),
            Background = new SolidColorBrush(Color.Parse("#323237")),
            Foreground = Brushes.White,
            PlaceholderForeground = new SolidColorBrush(Color.Parse("#9CA3AF")),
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
        bool isSelected = _viewModel.SelectedCourse?.ID == course.ID;

        var cardGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto")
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
            Text = $"{course.Code} | {course.Name}",
            FontWeight = FontWeight.Bold,
            FontSize = 13.5,
            Foreground = Brushes.White,
            TextWrapping = TextWrapping.Wrap
        });

        Grid.SetColumn(infoStack, 0);
        cardGrid.Children.Add(infoStack);

        var deleteBtn = new Button
        {
            Content = "🗑",
            Width = 30,
            Height = 30,
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            Foreground = new SolidColorBrush(Color.Parse("#FF5252")),
            CornerRadius = new CornerRadius(6),
            VerticalAlignment = VerticalAlignment.Center
        };

        deleteBtn.Click += async (_, e) =>
        {
            e.Handled = true;
            var owner = TopLevel.GetTopLevel(this) as Window;
            if (owner != null)
            {
                var confirm = new ConfirmDialog(
                    "Delete Course",
                    $"Delete {course.Code} — {course.Name} and all of its sessions and records?",
                    "Delete",
                    isDestructive: true);
                if (!await confirm.ShowDialogAsync(owner))
                    return;
            }

            try
            {
                await _viewModel.DeleteCourseAsync(course);
            }
            catch (Exception ex)
            {
                _viewModel.StatusMessage = $"Failed to delete course: {ex.Message}";
            }
        };

        Grid.SetColumn(deleteBtn, 1);
        cardGrid.Children.Add(deleteBtn);

        var cardBorder = new Border
        {
            MinHeight = 58,
            Background = new SolidColorBrush(Color.Parse("#2C2C31")),
            BorderBrush = isSelected
                ? new SolidColorBrush(Color.Parse("#2E7D32"))
                : Brushes.Transparent,
            BorderThickness = new Thickness(isSelected ? 1.5 : 0),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 10),
            Margin = new Thickness(0, 0, 0, 8),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = cardGrid
        };

        cardBorder.PointerPressed += async (_, e) =>
        {
            if (e.Source is Button) return;
            _viewModel.SelectedCourse = course;
            CourseSelected?.Invoke(course);
            await _viewModel.WaitForPendingLoadsAsync();
        };

        return cardBorder;
    }
}