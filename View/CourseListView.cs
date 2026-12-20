using System;
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

namespace ClassAideApp.View;

public class CourseListView : UserControl
{
    private readonly ClassViewModel _viewModel;
    private ListBox _courseList = null!;
    private TextBox _searchBox = null!;
    private TextBlock _emptyCoursesText = null!;
    public event Action<Course>? CourseSelected;
    private bool _isSubscribed;

    public CourseListView(ClassViewModel viewModel)
    {
       _viewModel = viewModel;
        DataContext = _viewModel;

        Content = BuildSidebarLayout();
        ApplyCourseFilter();

        AttachedToVisualTree += (_, _) => SubscribeEvents();
        DetachedFromVisualTree += (_, _) => UnsubscribeEvents();
        SubscribeEvents();
    }

    private void SubscribeEvents()
    {
        if (_isSubscribed) return;
        _isSubscribed = true;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.Courses.CollectionChanged += OnCoursesCollectionChanged;
        ApplyCourseFilter();
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        _isSubscribed = false;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel.Courses.CollectionChanged -= OnCoursesCollectionChanged;
    }



    private void OnCoursesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => Dispatcher.UIThread.Post(ApplyCourseFilter);

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ClassViewModel.SelectedCourse))
        {
            Dispatcher.UIThread.Post(ApplyCourseFilter);
        }
    }

    private void ApplyCourseFilter()
    {
        if (_courseList is null) return;

        string query = _searchBox?.Text?.Trim().ToLowerInvariant() ?? string.Empty;
        var filtered = string.IsNullOrEmpty(query)
            ? _viewModel.Courses.ToList()
            : _viewModel.Courses
                .Where(c => c.Code.ToLowerInvariant().Contains(query)
                         || c.Name.ToLowerInvariant().Contains(query))
                .ToList();

        _courseList.ItemsSource = filtered;

        if (_emptyCoursesText is not null)
        {
            _emptyCoursesText.Text = string.IsNullOrEmpty(query)
                ? "No classes added yet. Click + ADD CLASS to create one."
                : "No matching classes found.";
            _emptyCoursesText.IsVisible = filtered.Count == 0;
        }
    }

    private Control BuildSidebarLayout()
    {
        var outerBorder = new Border
        {
            Background = AppTheme.Brush("#0D1915"),
            BorderBrush = AppTheme.Brush("#1F3830"),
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

        var titleStack = new StackPanel { Spacing = 2 };
        titleStack.Children.Add(new TextBlock
        {
            Text = "MY CLASSES",
            FontWeight = FontWeight.Bold,
            FontSize = 16,
            LetterSpacing = 0.6,
            Foreground = AppTheme.Brush(AppTheme.Ink)
        });
        titleStack.Children.Add(new TextBlock
        {
            Text = "Manage your classes and sessions",
            FontSize = 11.5,
            Foreground = AppTheme.Brush("#8FB3A8")
        });

        headerStack.Children.Add(titleStack);

        var addButton = AppTheme.Btn("+ ADD CLASS", "secondary", new Thickness(12, 10));
        addButton.FontSize = 12;
        addButton.HorizontalAlignment = HorizontalAlignment.Stretch;
        addButton.Click += async (_, _) => await OpenAddCourseDialogAsync();

        headerStack.Children.Add(addButton);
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

    private Control BuildSearchBox()
    {
        _searchBox = AppTheme.Input("Search code or name...");
        _searchBox.Margin = new Thickness(16, 0, 16, 12);
        _searchBox.Padding = new Thickness(10, 8);
        _searchBox.FontSize = 12.5;
        _searchBox.TextChanged += (_, _) => ApplyCourseFilter();
        return _searchBox;
    }

    private Control BuildCourseListBox()
    {
        var listHost = new Grid();

        _emptyCoursesText = new TextBlock
        {
            Foreground = AppTheme.Brush("#8FB3A8"),
            FontSize = 12.5,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(20, 24),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            IsVisible = false
        };
        listHost.Children.Add(_emptyCoursesText);

        _courseList = new ListBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Margin = new Thickness(12, 0, 12, 12),
            ItemsSource = _viewModel.Courses,
            ItemsPanel = new FuncTemplate<Panel>(() => new StackPanel())!
        };

        ScrollViewer.SetHorizontalScrollBarVisibility(_courseList, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(_courseList, ScrollBarVisibility.Auto);

        var itemStretchStyle = new Style(x => x.OfType<ListBoxItem>());
        itemStretchStyle.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        itemStretchStyle.Setters.Add(new Setter(PaddingProperty, new Thickness(0)));
        itemStretchStyle.Setters.Add(new Setter(MarginProperty, new Thickness(0)));
        itemStretchStyle.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        _courseList.Styles.Add(itemStretchStyle);

        _courseList.ItemTemplate = new FuncDataTemplate<Course>((course, _) =>
        {
            if (course is null) return new Border { Height = 0 };
            return BuildCourseCard(course);
        });

        listHost.Children.Add(_courseList);
        return listHost;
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
            Spacing = 3
        };

        infoStack.Children.Add(new TextBlock
        {
            Text = course.Code,
            FontWeight = FontWeight.Bold,
            FontSize = 12,
            LetterSpacing = 0.4,
            Foreground = isSelected
                ? AppTheme.Brush(AppTheme.AccentInk)
                : AppTheme.Brush("#8FB3A8")
        });

        infoStack.Children.Add(new TextBlock
        {
            Text = course.Name,
            FontWeight = FontWeight.SemiBold,
            FontSize = 13.5,
            Foreground = AppTheme.Brush(AppTheme.Ink),
            TextWrapping = TextWrapping.Wrap
        });

        Grid.SetColumn(infoStack, 0);
        cardGrid.Children.Add(infoStack);

        var deleteBtn = AppTheme.Btn("\u2715", "danger-ghost", new Thickness(0));
        deleteBtn.Width = 28;
        deleteBtn.Height = 28;
        deleteBtn.FontSize = 12;
        deleteBtn.VerticalAlignment = VerticalAlignment.Center;
        ToolTip.SetTip(deleteBtn, "Delete course");
        deleteBtn.Click += async (_, e) =>
        {
            e.Handled = true;
            var owner = TopLevel.GetTopLevel(this) as Window;
            if (owner is null) return;

            var confirm = new ConfirmDialog(
                "Delete Course",
                $"Delete {course.Code} — {course.Name} and all of its sessions and records?",
                "Delete",
                isDestructive: true);
            if (!await confirm.ShowDialogAsync(owner))
                return;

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

        var normalBg = AppTheme.Brush(isSelected ? AppTheme.AccentSoft : "#162A23");
        var hoverBg = AppTheme.Brush(isSelected ? AppTheme.AccentSoftHover : "#1B3129");

        var cardBorder = new Border
        {
            MinHeight = 62,
            Background = normalBg,
            BorderBrush = isSelected
                ? AppTheme.Brush(AppTheme.Accent)
                : AppTheme.Brush("#24413A"),
            BorderThickness = new Thickness(isSelected ? 1.5 : 1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 10),
            Margin = new Thickness(0, 0, 0, 8),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = cardGrid
        };

        cardBorder.PointerEntered += (_, _) => cardBorder.Background = hoverBg;
        cardBorder.PointerExited += (_, _) => cardBorder.Background = normalBg;

        cardBorder.PointerPressed += async (_, e) =>
        {
            if (e.Source is Button) return;

            // Switching classes reloads attendance and throws away unsaved P/A marks.
            if (_viewModel.HasUnsavedChanges && _viewModel.SelectedCourse?.ID != course.ID)
            {
                var owner = TopLevel.GetTopLevel(this) as Window;
                if (owner is null) return;

                var discard = new ConfirmDialog(
                    "Discard unsaved attendance?",
                    "You have attendance marks that are not saved. Switching classes will discard them.",
                    "Discard and Switch",
                    isDestructive: true);
                if (!await discard.ShowDialogAsync(owner))
                    return;
            }

            try
            {
                _viewModel.SelectedCourse = course;
                CourseSelected?.Invoke(course);
                await _viewModel.WaitForPendingLoadsAsync();
            }
            catch (Exception ex)
            {
                _viewModel.StatusMessage = $"Couldn't open course: {ex.Message}";
            }
        };

        return cardBorder;
    }
}