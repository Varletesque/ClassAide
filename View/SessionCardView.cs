using System;
using System.ComponentModel;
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

namespace ClassAideApp.View;

public class SessionCardView : UserControl
{
    private readonly CourseViewModel _viewModel;
    private readonly Action _onBackToHistory;
    private readonly Action _onSaveAndClose;

    private Control _attendanceBodyView = null!;
    private GroupMakerView _groupMakerView = null!;
    private StudentPickerView _pickerView = null!;
    private ContentControl _bodyHost = null!;

    private TextBlock _courseHeaderText = null!;
    private Button _attendanceTabButton = null!;
    private Button _randomToolsTabButton = null!;
    private Button _pickerTabButton = null!;
    private ListBox _studentCardsList = null!;
    private TextBlock _emptyRosterText = null!;
    private TextBlock _studentCountText = null!;

    public SessionCardView(CourseViewModel viewModel, Action onBackToHistory, Action onSaveAndClose)
    {
        _viewModel = viewModel;
        _onBackToHistory = onBackToHistory;
        _onSaveAndClose = onSaveAndClose;

        DataContext = _viewModel;

        _attendanceBodyView = BuildAttendanceBody();
        _groupMakerView = new GroupMakerView(_viewModel);
        _pickerView = new StudentPickerView(_viewModel);

        Content = BuildMainLayout();

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        this.DetachedFromVisualTree += (_, _) => _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

        UpdateHeaderDate();
        SetActiveTab("Attendance");
    }

    public void ForceUpdateDate()
    {
        UpdateHeaderDate();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CourseViewModel.SelectedDate))
        {
            Dispatcher.UIThread.Post(UpdateHeaderDate);
        }
        else if (e.PropertyName == nameof(CourseViewModel.AttendanceList))
        {
            Dispatcher.UIThread.Post(RefreshStudentList);
        }
    }

    private void UpdateHeaderDate()
    {
        if (_courseHeaderText != null && DateTime.TryParse(_viewModel.SelectedDate, out var date))
        {
            _courseHeaderText.Text = date.ToString("MMM dd, yyyy");
        }
    }

    private void SetActiveTab(string tabName)
    {
        if (_bodyHost == null) return;

        _attendanceTabButton.Foreground = new SolidColorBrush(Color.Parse("#9CA3AF"));
        _attendanceTabButton.BorderBrush = Brushes.Transparent;

        _randomToolsTabButton.Foreground = new SolidColorBrush(Color.Parse("#9CA3AF"));
        _randomToolsTabButton.BorderBrush = Brushes.Transparent;

        _pickerTabButton.Foreground = new SolidColorBrush(Color.Parse("#9CA3AF"));
        _pickerTabButton.BorderBrush = Brushes.Transparent;

        if (tabName == "Attendance")
        {
            _bodyHost.Content = _attendanceBodyView;
            _attendanceTabButton.Foreground = Brushes.White;
            _attendanceTabButton.BorderBrush = new SolidColorBrush(Color.Parse("#2E7D32"));
        }
        else if (tabName == "GroupMaker")
        {
            _bodyHost.Content = _groupMakerView;
            _randomToolsTabButton.Foreground = Brushes.White;
            _randomToolsTabButton.BorderBrush = new SolidColorBrush(Color.Parse("#2E7D32"));
        }
        else if (tabName == "Picker")
        {
            _bodyHost.Content = _pickerView;
            _pickerTabButton.Foreground = Brushes.White;
            _pickerTabButton.BorderBrush = new SolidColorBrush(Color.Parse("#2E7D32"));
        }
    }

    private Control BuildMainLayout()
    {
        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, *"),
            Background = new SolidColorBrush(Color.Parse("#18181B"))
        };

        Control topBar = BuildTopBar();
        Grid.SetRow(topBar, 0);
        rootGrid.Children.Add(topBar);

        _bodyHost = new ContentControl
        {
            Content = _attendanceBodyView
        };
        Grid.SetRow(_bodyHost, 1);
        rootGrid.Children.Add(_bodyHost);

        return rootGrid;
    }

    private Control BuildTopBar()
    {
        var topBarContainer = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#222226")),
            BorderBrush = new SolidColorBrush(Color.Parse("#323238")),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(28, 16)
        };

        var topBarStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 14
        };

        topBarStack.Children.Add(BuildTopBarHeaderRow());
        topBarStack.Children.Add(BuildTabsRow());

        topBarContainer.Child = topBarStack;
        return topBarContainer;
    }

    private Control BuildTopBarHeaderRow()
    {
        var headerGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto, *, Auto")
        };

        var backToSectionBtn = new Button
        {
            Content = "< Back to Section",
            Background = Brushes.Transparent,
            Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
            Padding = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 13
        };
        backToSectionBtn.Click += async (_, _) =>
        {
            var owner = TopLevel.GetTopLevel(this) as Window;
            if (owner != null)
            {
                var confirm = new ConfirmDialog(
                    "Leave Session",
                    "Save changes before returning to the section?",
                    "Save & Leave",
                    isDestructive: false);
                if (await confirm.ShowDialogAsync(owner))
                {
                    await _viewModel.SaveAttendanceAsync();
                }
            }
            _onBackToHistory();
        };
        Grid.SetColumn(backToSectionBtn, 0);
        headerGrid.Children.Add(backToSectionBtn);

        _courseHeaderText = new TextBlock
        {
            Text = string.Empty,
            FontSize = 19,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(_courseHeaderText, 1);
        headerGrid.Children.Add(_courseHeaderText);

        var saveCloseBtn = new Button
        {
            Content = "SAVE & CLOSE",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(16, 8),
            FontSize = 12
        };
        saveCloseBtn.Click += async (_, _) =>
        {
            await _viewModel.SaveAttendanceAsync();
            _onSaveAndClose();
        };
        Grid.SetColumn(saveCloseBtn, 2);
        headerGrid.Children.Add(saveCloseBtn);

        return headerGrid;
    }

    private Control BuildTabsRow()
    {
        var tabsStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 28,
            Margin = new Thickness(0, 6, 0, 0)
        };

        _attendanceTabButton = new Button
        {
            Content = "ATTENDANCE",
            Background = Brushes.Transparent,
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            FontSize = 12,
            Padding = new Thickness(0, 0, 0, 6),
            BorderThickness = new Thickness(0, 0, 0, 2.5),
            BorderBrush = new SolidColorBrush(Color.Parse("#2E7D32"))
        };
        _attendanceTabButton.Click += (_, _) => SetActiveTab("Attendance");

        _randomToolsTabButton = new Button
        {
            Content = "GROUP MAKER",
            Background = Brushes.Transparent,
            Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
            FontWeight = FontWeight.Bold,
            FontSize = 12,
            Padding = new Thickness(0, 0, 0, 6),
            BorderThickness = new Thickness(0, 0, 0, 2.5),
            BorderBrush = Brushes.Transparent
        };
        _randomToolsTabButton.Click += (_, _) => SetActiveTab("GroupMaker");

        _pickerTabButton = new Button
        {
            Content = "PICKER",
            Background = Brushes.Transparent,
            Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
            FontWeight = FontWeight.Bold,
            FontSize = 12,
            Padding = new Thickness(0, 0, 0, 6),
            BorderThickness = new Thickness(0, 0, 0, 2.5),
            BorderBrush = Brushes.Transparent
        };
        _pickerTabButton.Click += (_, _) => SetActiveTab("Picker");

        tabsStack.Children.Add(_attendanceTabButton);
        tabsStack.Children.Add(_randomToolsTabButton);
        tabsStack.Children.Add(_pickerTabButton);

        return tabsStack;
    }

    private Control BuildAttendanceActionBar()
    {
        var actionGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto, *, Auto"),
            Margin = new Thickness(0, 0, 0, 14)
        };

        var leftButtons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };

        var markAllPresentBtn = CreateToolbarButton("All Present", "#323237");
        markAllPresentBtn.Click += (_, _) =>
        {
            _viewModel.SetAllAttendance(true);
            RefreshStudentList();
        };

        var markAllAbsentBtn = CreateToolbarButton("All Absent", "#323237");
        markAllAbsentBtn.Click += (_, _) =>
        {
            _viewModel.SetAllAttendance(false);
            RefreshStudentList();
        };

        leftButtons.Children.Add(markAllPresentBtn);
        leftButtons.Children.Add(markAllAbsentBtn);
        Grid.SetColumn(leftButtons, 0);
        actionGrid.Children.Add(leftButtons);

        _studentCountText = new TextBlock
        {
            Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 0, 14, 0),
            [!TextBlock.TextProperty] = new Binding(nameof(CourseViewModel.AttendanceList) + ".Count")
            {
                StringFormat = "{0} students"
            }
        };
        Grid.SetColumn(_studentCountText, 1);
        actionGrid.Children.Add(_studentCountText);

        var addStudentBtn = CreateToolbarButton("+ ADD STUDENT", "#323237");
        addStudentBtn.Click += async (_, _) => await OpenAddStudentDialogAsync();
        Grid.SetColumn(addStudentBtn, 2);
        actionGrid.Children.Add(addStudentBtn);

        return actionGrid;
    }

    private static Button CreateToolbarButton(string label, string hexColor)
    {
        return new Button
        {
            Content = label,
            Background = new SolidColorBrush(Color.Parse(hexColor)),
            Foreground = Brushes.White,
            FontWeight = FontWeight.SemiBold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 7),
            FontSize = 12
        };
    }

    private async System.Threading.Tasks.Task OpenAddStudentDialogAsync()
    {
        Course? selectedCourse = _viewModel.SelectedCourse;
        if (selectedCourse is null) return;

        var parentWindow = TopLevel.GetTopLevel(this) as Window;
        if (parentWindow is null) return;

        var dialog = new StudentManagementDialog(selectedCourse, _viewModel);
        bool saved = await dialog.ShowDialogAsync(parentWindow);

        if (saved)
        {
            _viewModel.StatusMessage = $"Students updated for {selectedCourse.Code}";
            await _viewModel.WaitForPendingLoadsAsync();
            await _viewModel.LoadAttendanceAsync();
            await _viewModel.WaitForPendingLoadsAsync();
            RefreshStudentList();
        }
    }

    private void RefreshStudentList()
    {
        if (_studentCardsList == null) return;

        _studentCardsList.ItemsSource = null;
        _studentCardsList.ItemsSource = _viewModel.AttendanceList;

        if (_emptyRosterText != null)
        {
            _emptyRosterText.IsVisible = _viewModel.AttendanceList.Count == 0;
        }
    }

    private Control BuildAttendanceBody()
    {
        var bodyContainer = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, *, Auto"),
            Margin = new Thickness(28, 18)
        };

        Control actionBar = BuildAttendanceActionBar();
        Grid.SetRow(actionBar, 0);
        bodyContainer.Children.Add(actionBar);

        _emptyRosterText = new TextBlock
        {
            Text = "No students in this class yet.",
            Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false
        };
        bodyContainer.Children.Add(_emptyRosterText);

        _studentCardsList = new ListBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            ItemsSource = _viewModel.AttendanceList,
            ItemsPanel = new FuncTemplate<Panel>(() => new StackPanel())!
        };

        ScrollViewer.SetHorizontalScrollBarVisibility(_studentCardsList, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(_studentCardsList, ScrollBarVisibility.Auto);

        var cardStretchStyle = new Style(x => x.OfType<ListBoxItem>());
        cardStretchStyle.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        cardStretchStyle.Setters.Add(new Setter(PaddingProperty, new Thickness(0)));
        _studentCardsList.Styles.Add(cardStretchStyle);

        _studentCardsList.ItemTemplate = new FuncDataTemplate<AttendanceItemViewModel>((item, _) =>
        {
            if (item is null) return new Border { Height = 0 };
            return BuildStudentCard(item);
        });

        Grid.SetRow(_studentCardsList, 1);
        bodyContainer.Children.Add(_studentCardsList);

        var footerGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto"),
            Margin = new Thickness(0, 14, 0, 0)
        };

        var legendText = new TextBlock
        {
            Text = "P Present  ·  A Absent",
            Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(legendText, 0);
        footerGrid.Children.Add(legendText);

        var saveBtn = new Button
        {
            Content = "SAVE ATTENDANCE",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(20, 10),
            FontSize = 12
        };
        saveBtn.Click += async (_, _) =>
        {
            await _viewModel.SaveAttendanceAsync();
            _onSaveAndClose();
        };
        Grid.SetColumn(saveBtn, 1);
        footerGrid.Children.Add(saveBtn);

        Grid.SetRow(footerGrid, 2);
        bodyContainer.Children.Add(footerGrid);

        return bodyContainer;
    }

    private Control BuildStudentCard(AttendanceItemViewModel item)
    {
        var cardBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#26262B")),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 10),
            Margin = new Thickness(0, 0, 0, 6)
        };

        var cardGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto, Auto")
        };

        Control studentInfo = BuildStudentInfoBlock(item);
        Grid.SetColumn(studentInfo, 0);
        cardGrid.Children.Add(studentInfo);

        Control stateBadge = BuildAttendanceStateBox(item);
        Grid.SetColumn(stateBadge, 1);
        cardGrid.Children.Add(stateBadge);

        Control removeButton = BuildRemoveStudentButton(item);
        Grid.SetColumn(removeButton, 2);
        cardGrid.Children.Add(removeButton);

        cardBorder.Child = cardGrid;
        return cardBorder;
    }

    private Control BuildRemoveStudentButton(AttendanceItemViewModel item)
    {
        var removeStudentButton = new Button
        {
            Content = "🗑",
            Width = 32,
            Height = 30,
            FontSize = 13,
            Padding = new Thickness(0),
            Background = new SolidColorBrush(Color.Parse("#323237")),
            Foreground = new SolidColorBrush(Color.Parse("#FF5252")),
            CornerRadius = new CornerRadius(6),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0),
            [!Button.IsEnabledProperty] = new Binding(nameof(CourseViewModel.CanRemoveStudents))
        };

        removeStudentButton.Click += async (_, e) =>
        {
            e.Handled = true;
            var owner = TopLevel.GetTopLevel(this) as Window;
            if (owner != null)
            {
                var confirm = new ConfirmDialog(
                    "Remove Student",
                    $"Remove {item.DisplayName} from this session?",
                    "Remove",
                    isDestructive: true);
                if (!await confirm.ShowDialogAsync(owner))
                    return;
            }

            await _viewModel.RemoveStudentAsync(item.Student);
            await _viewModel.WaitForPendingLoadsAsync();
            await _viewModel.LoadAttendanceAsync();
            await _viewModel.WaitForPendingLoadsAsync();
            RefreshStudentList();
        };

        return removeStudentButton;
    }

    private static Control BuildStudentInfoBlock(AttendanceItemViewModel item)
    {
        return new TextBlock
        {
            Text = item.DisplayName,
            FontSize = 13.5,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private static Control BuildAttendanceStateBox(AttendanceItemViewModel item)
    {
        var stateStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };

        Button CreateStateButton(string label)
        {
            return new Button
            {
                Content = label,
                Width = 32,
                Height = 30,
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(6),
                FontSize = 12,
                FontWeight = FontWeight.Bold,
                Foreground = Brushes.White,
                Background = new SolidColorBrush(Color.Parse("#323237")),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };
        }

        var pBtn = CreateStateButton("P");
        var aBtn = CreateStateButton("A");

        void UpdateVisuals()
        {
            if (item.IsPresent)
            {
                pBtn.Background = new SolidColorBrush(Color.Parse("#2E7D32"));
                aBtn.Background = new SolidColorBrush(Color.Parse("#323237"));
            }
            else
            {
                pBtn.Background = new SolidColorBrush(Color.Parse("#323237"));
                aBtn.Background = new SolidColorBrush(Color.Parse("#C62828"));
            }
        }

        UpdateVisuals();

        // Update visuals in place without resetting ListBox scroll position
        pBtn.Click += (_, e) =>
        {
            e.Handled = true;
            item.IsPresent = true;
            UpdateVisuals();
        };
        aBtn.Click += (_, e) =>
        {
            e.Handled = true;
            item.IsPresent = false;
            UpdateVisuals();
        };

        stateStack.Children.Add(pBtn);
        stateStack.Children.Add(aBtn);

        return stateStack;
    }
}