using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using ClassAideApp.Model;
using ClassAideApp.Service;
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
    private Control _logsBodyView = null!;
    private ContentControl _bodyHost = null!;

    private TextBlock _courseHeaderText = null!;
    private Button _attendanceTabButton = null!;
    private Button _GroupMakerTabButton = null!;
    private Button _pickerTabButton = null!;
    private Button _logsTabButton = null!;
    private ListBox _studentCardsList = null!;
    private TextBlock _emptyRosterText = null!;
    private TextBlock _studentCountText = null!;
    private StackPanel _logsListPanel = null!;
    private TextBlock _emptyLogsText = null!;

    public SessionCardView(CourseViewModel viewModel, Action onBackToHistory, Action onSaveAndClose)
    {
        _viewModel = viewModel;
        _onBackToHistory = onBackToHistory;
        _onSaveAndClose = onSaveAndClose;

        DataContext = _viewModel;

        _attendanceBodyView = BuildAttendanceBody();
        _groupMakerView = new GroupMakerView(_viewModel);
        _pickerView = new StudentPickerView(_viewModel);
        _logsBodyView = BuildLogsBody();

        Content = BuildMainLayout();

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.ActivityLogs.CollectionChanged += OnActivityLogsCollectionChanged;
        this.DetachedFromVisualTree += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.ActivityLogs.CollectionChanged -= OnActivityLogsCollectionChanged;
        };

        UpdateHeaderDate();
        RefreshLogsList();
        SetActiveTab("Attendance");
    }

    public void ForceUpdateDate()
    {
        UpdateHeaderDate();
        RefreshLogsList();
    }

    private void OnActivityLogsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Dispatcher.UIThread.Post(RefreshLogsList);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CourseViewModel.SelectedDate))
        {
            Dispatcher.UIThread.Post(() =>
            {
                UpdateHeaderDate();
                RefreshLogsList();
            });
        }
        else if (e.PropertyName == nameof(CourseViewModel.AttendanceList))
        {
            Dispatcher.UIThread.Post(RefreshStudentList);
        }
        else if (e.PropertyName == nameof(CourseViewModel.ActivityLogs))
        {
            Dispatcher.UIThread.Post(RefreshLogsList);
        }
    }

    private void UpdateHeaderDate()
    {
        if (_courseHeaderText != null && DateTime.TryParse(_viewModel.SelectedDate, out var date))
        {
            _courseHeaderText.Text = date.ToString("MMM dd, yyyy");
        }
    }

    private async Task SaveSessionDataAsync()
    {
        await _viewModel.SaveAttendanceAsync();
        if (_viewModel.Groups.Count > 0)
        {
            await _viewModel.SaveGroupsAsync();
        }
    }

    private void SetActiveTab(string tabName)
    {
        if (_bodyHost == null) return;

        _attendanceTabButton.Foreground = new SolidColorBrush(Color.Parse("#9CA3AF"));
        _attendanceTabButton.BorderBrush = Brushes.Transparent;

        _GroupMakerTabButton.Foreground = new SolidColorBrush(Color.Parse("#9CA3AF"));
        _GroupMakerTabButton.BorderBrush = Brushes.Transparent;

        _pickerTabButton.Foreground = new SolidColorBrush(Color.Parse("#9CA3AF"));
        _pickerTabButton.BorderBrush = Brushes.Transparent;

        _logsTabButton.Foreground = new SolidColorBrush(Color.Parse("#9CA3AF"));
        _logsTabButton.BorderBrush = Brushes.Transparent;

        if (tabName == "Attendance")
        {
            _bodyHost.Content = _attendanceBodyView;
            _attendanceTabButton.Foreground = Brushes.White;
            _attendanceTabButton.BorderBrush = new SolidColorBrush(Color.Parse("#2E7D32"));
        }
        else if (tabName == "GroupMaker")
        {
            _bodyHost.Content = _groupMakerView;
            _GroupMakerTabButton.Foreground = Brushes.White;
            _GroupMakerTabButton.BorderBrush = new SolidColorBrush(Color.Parse("#2E7D32"));
        }
        else if (tabName == "Picker")
        {
            _bodyHost.Content = _pickerView;
            _pickerTabButton.Foreground = Brushes.White;
            _pickerTabButton.BorderBrush = new SolidColorBrush(Color.Parse("#2E7D32"));
        }
        else if (tabName == "Logs")
        {
            RefreshLogsList();
            _bodyHost.Content = _logsBodyView;
            _logsTabButton.Foreground = Brushes.White;
            _logsTabButton.BorderBrush = new SolidColorBrush(Color.Parse("#2E7D32"));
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
                    await SaveSessionDataAsync();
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
            await SaveSessionDataAsync();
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

        _attendanceTabButton = CreateTabButton("ATTENDANCE", isDefaultActive: true);
        _attendanceTabButton.Click += (_, _) => SetActiveTab("Attendance");

        _GroupMakerTabButton = CreateTabButton("GROUP MAKER");
        _GroupMakerTabButton.Click += (_, _) => SetActiveTab("GroupMaker");

        _pickerTabButton = CreateTabButton("PICKER");
        _pickerTabButton.Click += (_, _) => SetActiveTab("Picker");

        _logsTabButton = CreateTabButton("LOGS");
        _logsTabButton.Click += (_, _) => SetActiveTab("Logs");

        tabsStack.Children.Add(_attendanceTabButton);
        tabsStack.Children.Add(_GroupMakerTabButton);
        tabsStack.Children.Add(_pickerTabButton);
        tabsStack.Children.Add(_logsTabButton);

        return tabsStack;
    }

    private static Button CreateTabButton(string title, bool isDefaultActive = false)
    {
        return new Button
        {
            Content = title,
            Background = Brushes.Transparent,
            Foreground = isDefaultActive ? Brushes.White : new SolidColorBrush(Color.Parse("#9CA3AF")),
            FontWeight = FontWeight.Bold,
            FontSize = 12,
            Padding = new Thickness(0, 0, 0, 6),
            BorderThickness = new Thickness(0, 0, 0, 2.5),
            BorderBrush = isDefaultActive ? new SolidColorBrush(Color.Parse("#2E7D32")) : Brushes.Transparent
        };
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

        var exportCsvBtn = CreateToolbarButton("Export CSV", "#323237");
        exportCsvBtn.Click += async (_, _) => await ExportAttendanceCsvAsync();

        leftButtons.Children.Add(markAllPresentBtn);
        leftButtons.Children.Add(markAllAbsentBtn);
        leftButtons.Children.Add(exportCsvBtn);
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

    private async Task ExportAttendanceCsvAsync()
{
    var owner = TopLevel.GetTopLevel(this) as Window;
    var course = _viewModel.SelectedCourse;
    if (owner is null || course is null) return;

    try
    {
        string sessionDate = _viewModel.SelectedDate ?? string.Empty;
        string defaultFileName = CsvAttendanceExporter.BuildDefaultFileName(course, sessionDate);

        var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export Attendance CSV",
            SuggestedFileName = defaultFileName,
            DefaultExtension = "csv",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("CSV Files")
                {
                    Patterns = new[] { "*.csv" }
                }
            }
        });

        if (file is null) return;

        string targetPath = file.TryGetLocalPath() ?? file.Path.LocalPath;
        var records = _viewModel.AttendanceList
            .Select(item => new StudentAttendance(item.Student, item.IsPresent))
            .ToList();

        await CsvAttendanceExporter.ExportToFileAsync(
            targetPath,
            course,
            sessionDate,
            records);

        _viewModel.StatusMessage = $"Exported attendance CSV to {targetPath}";
    }
    catch (Exception ex)
    {
        _viewModel.StatusMessage = $"CSV export failed: {ex.Message}";
    }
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

    private async Task OpenAddStudentDialogAsync()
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

        var legendText = new TextBlock
        {
            Text = "P Present  ·  A Absent",
            Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
            FontSize = 12,
            Margin = new Thickness(0, 14, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetRow(legendText, 2);
        bodyContainer.Children.Add(legendText);

        return bodyContainer;
    }

    private Control BuildLogsBody()
    {
        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, *"),
            Margin = new Thickness(28, 18)
        };

        var headerGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto"),
            Margin = new Thickness(0, 0, 0, 14)
        };

        headerGrid.Children.Add(new TextBlock
        {
            Text = "Activity History",
            FontSize = 16,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center
        });

        var clearBtn = CreateToolbarButton("Clear History", "#323237");
        clearBtn.Click += async (_, _) =>
        {
            var owner = TopLevel.GetTopLevel(this) as Window;
            if (owner != null)
            {
                var confirm = new ConfirmDialog(
                    "Clear Activity History",
                    "Clear all recorded activity logs for this course?",
                    "Clear History",
                    isDestructive: true);
                if (!await confirm.ShowDialogAsync(owner))
                    return;
            }

            await ClearActivityLogsAsync();
        };
        Grid.SetColumn(clearBtn, 1);
        headerGrid.Children.Add(clearBtn);

        Grid.SetRow(headerGrid, 0);
        rootGrid.Children.Add(headerGrid);

        var contentHost = new Grid();

        _emptyLogsText = new TextBlock
        {
            Text = "No activity recorded yet.",
            Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
            FontSize = 13.5,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false
        };
        contentHost.Children.Add(_emptyLogsText);

        _logsListPanel = new StackPanel
        {
            Spacing = 8
        };

        var scrollViewer = new ScrollViewer
        {
            Content = _logsListPanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        contentHost.Children.Add(scrollViewer);

        Grid.SetRow(contentHost, 1);
        rootGrid.Children.Add(contentHost);

        return rootGrid;
    }

    private void RefreshLogsList()
    {
        if (_logsListPanel == null) return;

        _logsListPanel.Children.Clear();

        var logs = _viewModel.ActivityLogs?
            .Where(l => string.IsNullOrWhiteSpace(_viewModel.SelectedDate) || l.Date == _viewModel.SelectedDate)
            .ToList() ?? new System.Collections.Generic.List<ActivityLog>();

        if (_emptyLogsText != null)
        {
            _emptyLogsText.IsVisible = logs.Count == 0;
        }

        foreach (var log in logs)
        {
            _logsListPanel.Children.Add(BuildLogCard(log));
        }
    }

    private static Control BuildLogCard(ActivityLog log)
    {
        string typeTag = (log.ActivityType ?? "ACTIVITY").ToUpperInvariant();
        string description = GetLogDescription(log);
        string timestamp = GetLogTimestamp(log);

        var cardBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#222226")),
            BorderBrush = new SolidColorBrush(Color.Parse("#323238")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 12)
        };

        var rowGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto")
        };

        var leftStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };

        leftStack.Children.Add(new TextBlock
        {
            Text = $"[{typeTag}]",
            Foreground = new SolidColorBrush(Color.Parse("#4ADE80")),
            FontWeight = FontWeight.Bold,
            FontSize = 12.5,
            VerticalAlignment = VerticalAlignment.Center
        });

        leftStack.Children.Add(new TextBlock
        {
            Text = description,
            Foreground = Brushes.White,
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Center
        });

        Grid.SetColumn(leftStack, 0);
        rowGrid.Children.Add(leftStack);

        var timeBlock = new TextBlock
        {
            Text = timestamp,
            Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(timeBlock, 1);
        rowGrid.Children.Add(timeBlock);

        cardBorder.Child = rowGrid;
        return cardBorder;
    }

    private static string GetLogDescription(ActivityLog log)
    {
        foreach (var propName in new[] { "Description", "Details", "Message", "Summary" })
        {
            var prop = log.GetType().GetProperty(propName, BindingFlags.Public | BindingFlags.Instance);
            if (prop?.GetValue(log) is string val && !string.IsNullOrWhiteSpace(val))
                return val;
        }
        return log.ToString() ?? string.Empty;
    }

    private static string GetLogTimestamp(ActivityLog log)
    {
        foreach (var propName in new[] { "Timestamp", "Time", "CreatedAt", "LoggedAt" })
        {
            var prop = log.GetType().GetProperty(propName, BindingFlags.Public | BindingFlags.Instance);
            var raw = prop?.GetValue(log);
            if (raw is DateTime dt)
                return dt.ToString("hh:mm tt");
            if (raw is string str && !string.IsNullOrWhiteSpace(str))
                return str;
        }
        return log.Date ?? string.Empty;
    }

    private async Task ClearActivityLogsAsync()
    {
        var clearMethod = _viewModel.GetType().GetMethod("ClearActivityLogsAsync", BindingFlags.Public | BindingFlags.Instance)
                          ?? _viewModel.GetType().GetMethod("ClearLogsAsync", BindingFlags.Public | BindingFlags.Instance);

        if (clearMethod != null)
        {
            var result = clearMethod.Invoke(_viewModel, null);
            if (result is Task task)
            {
                await task;
            }
        }
        else
        {
            _viewModel.ActivityLogs.Clear();
        }

        _viewModel.StatusMessage = "Activity history cleared";
        RefreshLogsList();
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
        var toggleBtn = new ToggleButton
        {
            Width = 36,
            Height = 30,
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(6),
            FontSize = 12,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        void SyncVisuals()
        {
            bool isPresent = item.IsPresent;
            toggleBtn.IsChecked = isPresent;
            toggleBtn.Content = isPresent ? "P" : "A";
            toggleBtn.Background = new SolidColorBrush(Color.Parse(isPresent ? "#2E7D32" : "#C62828"));
        }

        SyncVisuals();

        // Flip state in place without resetting ListBox scroll position
        toggleBtn.Click += (_, e) =>
        {
            e.Handled = true;
            item.IsPresent = !item.IsPresent;
            SyncVisuals();
        };

        return toggleBtn;
    }
}