using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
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
    private readonly ClassViewModel _viewModel;
    private readonly Action _onBackToHistory;
    private readonly Action _onSaveAndClose;

    private Control _attendanceBodyView = null!;
    private GroupMakerView _groupMakerView = null!;
    private StudentPickerView _pickerView = null!;
    private SessionLogsView _logsBodyView = null!;
    private ContentControl _bodyHost = null!;

    private TextBlock _courseHeaderText = null!;
    private Button _attendanceTabButton = null!;
    private Button _GroupMakerTabButton = null!;
    private Button _pickerTabButton = null!;
    private Button _logsTabButton = null!;
    private ListBox _studentCardsList = null!;
    private TextBlock _emptyRosterText = null!;
    private TextBlock _studentCountText = null!;

    public SessionCardView(ClassViewModel viewModel, Action onBackToHistory, Action onSaveAndClose)
    {
        _viewModel = viewModel;
        _onBackToHistory = onBackToHistory;
        _onSaveAndClose = onSaveAndClose;

        DataContext = _viewModel;

        _attendanceBodyView = BuildAttendanceBody();
        _groupMakerView = new GroupMakerView(_viewModel);
        _pickerView = new StudentPickerView(_viewModel);
        _logsBodyView = new SessionLogsView(_viewModel);

        Content = BuildMainLayout();

        // SessionView swaps this whole view out when you go back to the session history.
        // Subscribe on attach so the handlers come back when a session is opened again.
        AttachedToVisualTree += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            ((INotifyCollectionChanged)_viewModel.AttendanceList).CollectionChanged -= OnRosterCollectionChanged;

            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            ((INotifyCollectionChanged)_viewModel.AttendanceList).CollectionChanged += OnRosterCollectionChanged;

            UpdateHeaderDate();
            UpdateEmptyRoster();
            _logsBodyView.RefreshLogs();
        };

        DetachedFromVisualTree += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            ((INotifyCollectionChanged)_viewModel.AttendanceList).CollectionChanged -= OnRosterCollectionChanged;
        };

        UpdateHeaderDate();
        UpdateEmptyRoster();
        _logsBodyView.RefreshLogs();
        SetActiveTab("Attendance");
    }

    public void ForceUpdateDate()
    {
        UpdateHeaderDate();
        _logsBodyView.RefreshLogs();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ClassViewModel.SelectedDate))
        {
            Dispatcher.UIThread.Post(() =>
            {
                UpdateHeaderDate();
                _logsBodyView.RefreshLogs();
            });
        }
    }

    private void OnRosterCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => Dispatcher.UIThread.Post(UpdateEmptyRoster);

    private void UpdateEmptyRoster()
    {
        if (_emptyRosterText != null)
            _emptyRosterText.IsVisible = _viewModel.AttendanceList.Count == 0;
    }

    private void UpdateHeaderDate()
    {
        if (_courseHeaderText != null
            && DateTime.TryParseExact(_viewModel.SelectedDate?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
        {
            _courseHeaderText.Text = date.ToString("MMM dd, yyyy", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Returns false when the save did not go through, so callers stay on the session.</summary>
    private async Task<bool> SaveSessionDataAsync()
    {
        try
        {
            await _viewModel.SaveAttendanceAsync();

            // SaveAttendanceAsync reports its own errors. If the marks are still unsaved, the save
            // failed or was refused, so do not close the session and lose them.
            if (_viewModel.HasUnsavedChanges) return false;

            if (_viewModel.Groups.Count > 0)
                await _viewModel.SaveGroupsAsync();

            return true;
        }
        catch (Exception ex)
        {
            _viewModel.StatusMessage = $"Couldn't save session: {ex.Message}";
            return false;
        }
    }

    private void SetActiveTab(string tabName)
    {
        if (_bodyHost == null) return;

        AppTheme.SetTabActive(_attendanceTabButton, tabName == "Attendance");
        AppTheme.SetTabActive(_GroupMakerTabButton, tabName == "GroupMaker");
        AppTheme.SetTabActive(_pickerTabButton, tabName == "Picker");
        AppTheme.SetTabActive(_logsTabButton, tabName == "Logs");

        switch (tabName)
        {
            case "Attendance":
                _bodyHost.Content = _attendanceBodyView;
                break;
            case "GroupMaker":
                _bodyHost.Content = _groupMakerView;
                break;
            case "Picker":
                _bodyHost.Content = _pickerView;
                break;
            case "Logs":
                _logsBodyView.RefreshLogs();
                _bodyHost.Content = _logsBodyView;
                break;
        }
    }

    private Control BuildMainLayout()
    {
        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, *"),
            Background = AppTheme.Brush("#18181B")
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
            Background = AppTheme.Brush("#222226"),
            BorderBrush = AppTheme.Brush("#323238"),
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

        var backToSectionBtn = AppTheme.Btn("\u2039  Back to Section", "ghost", new Thickness(10, 6));
        backToSectionBtn.FontSize = 13;
        backToSectionBtn.VerticalAlignment = VerticalAlignment.Center;
        backToSectionBtn.Click += async (_, _) =>
        {
            // Nothing edited: leave straight away, no prompt.
            if (!_viewModel.HasUnsavedChanges)
            {
                _onBackToHistory();
                return;
            }

            var owner = TopLevel.GetTopLevel(this) as Window;
            if (owner is null)
            {
                _onBackToHistory();
                return;
            }

            var choice = await new ChoiceDialog(
                "Unsaved attendance",
                "You marked attendance that has not been saved yet. Save it before leaving this session?",
                primaryText: "Save & Leave",
                secondaryText: "Discard",
                cancelText: "Keep Editing").ShowDialogAsync(owner);

            switch (choice)
            {
                case ChoiceResult.Primary:
                    if (await SaveSessionDataAsync())
                        _onBackToHistory();
                    break;
                case ChoiceResult.Secondary:
                    _onBackToHistory();
                    break;
                // Cancelled (Escape, close button, Keep Editing): stay on the session.
            }
        };
        Grid.SetColumn(backToSectionBtn, 0);
        headerGrid.Children.Add(backToSectionBtn);

        _courseHeaderText = new TextBlock
        {
            Text = string.Empty,
            FontSize = 19,
            FontWeight = FontWeight.Bold,
            Foreground = AppTheme.Brush(AppTheme.Ink),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(_courseHeaderText, 1);
        headerGrid.Children.Add(_courseHeaderText);

        var saveCloseBtn = AppTheme.Btn("SAVE & CLOSE", "primary", new Thickness(16, 9));
        saveCloseBtn.FontSize = 12;
        saveCloseBtn.VerticalAlignment = VerticalAlignment.Center;
        saveCloseBtn.Click += async (_, _) =>
        {
            if (await SaveSessionDataAsync())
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
            Spacing = 26,
            Margin = new Thickness(0, 4, 0, 0)
        };

        _attendanceTabButton = AppTheme.Tab("ATTENDANCE", active: true);
        _attendanceTabButton.Click += (_, _) => SetActiveTab("Attendance");

        _GroupMakerTabButton = AppTheme.Tab("GROUP MAKER");
        _GroupMakerTabButton.Click += (_, _) => SetActiveTab("GroupMaker");

        _pickerTabButton = AppTheme.Tab("PICKER");
        _pickerTabButton.Click += (_, _) => SetActiveTab("Picker");

        _logsTabButton = AppTheme.Tab("LOGS");
        _logsTabButton.Click += (_, _) => SetActiveTab("Logs");

        tabsStack.Children.Add(_attendanceTabButton);
        tabsStack.Children.Add(_GroupMakerTabButton);
        tabsStack.Children.Add(_pickerTabButton);
        tabsStack.Children.Add(_logsTabButton);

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

        var markAllPresentBtn = AppTheme.Btn("All Present", "secondary", new Thickness(12, 7));
        markAllPresentBtn.Click += (_, _) =>
        {
            _viewModel.SetAllAttendance(true);
        };

        var markAllAbsentBtn = AppTheme.Btn("All Absent", "secondary", new Thickness(12, 7));
        markAllAbsentBtn.Click += (_, _) =>
        {
            _viewModel.SetAllAttendance(false);
        };

        var exportCsvBtn = AppTheme.Btn("Export CSV", "secondary", new Thickness(12, 7));
        exportCsvBtn.Click += async (_, _) => await ExportAttendanceCsvAsync();

        leftButtons.Children.Add(markAllPresentBtn);
        leftButtons.Children.Add(markAllAbsentBtn);
        leftButtons.Children.Add(exportCsvBtn);
        Grid.SetColumn(leftButtons, 0);
        actionGrid.Children.Add(leftButtons);

        _studentCountText = new TextBlock
        {
            Foreground = AppTheme.Brush("#9CA3AF", 0.60),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 0, 14, 0),
            [!TextBlock.TextProperty] = new Binding(nameof(ClassViewModel.AttendanceList) + ".Count")
            {
                StringFormat = "{0} students"
            }
        };
        Grid.SetColumn(_studentCountText, 1);
        actionGrid.Children.Add(_studentCountText);

        var addStudentBtn = AppTheme.Btn("+ ADD STUDENT", "primary", new Thickness(12, 7));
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

    private async Task OpenAddStudentDialogAsync()
    {
        Course? selectedCourse = _viewModel.SelectedCourse;
        if (selectedCourse is null) return;

        var parentWindow = TopLevel.GetTopLevel(this) as Window;
        if (parentWindow is null) return;

        // Students are added and removed live, and the attendance draft follows them,
        // so there is nothing to reload (reloading would throw away unsaved marks).
        var dialog = new StudentManagementDialog(selectedCourse, _viewModel);
        await dialog.ShowDialogAsync(parentWindow);
        UpdateEmptyRoster();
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
            Foreground = AppTheme.Brush("#9CA3AF", 0.60),
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false
        };
        Grid.SetRow(_emptyRosterText, 1);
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
            Text = "P = Present   A = Absent",
            Foreground = AppTheme.Brush("#9CA3AF", 0.60),
            FontSize = 12,
            Margin = new Thickness(0, 14, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetRow(legendText, 2);
        bodyContainer.Children.Add(legendText);

        return bodyContainer;
    }

    private Control BuildStudentCard(AttendanceItemViewModel item)
    {
        var cardBorder = new Border
        {
            Background = AppTheme.Brush("#26262B"),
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
        var removeStudentButton = AppTheme.Btn("\u2715", "danger-ghost", new Thickness(0));
        removeStudentButton.Width = 30;
        removeStudentButton.Height = 30;
        removeStudentButton.FontSize = 12;
        removeStudentButton.Margin = new Thickness(8, 0, 0, 0);
        removeStudentButton[!Button.IsEnabledProperty] =
            new Binding(nameof(ClassViewModel.CanRemoveStudents)) { Source = _viewModel };

        ToolTip.SetTip(removeStudentButton, "Remove from class (not allowed while a saved session is open)");
        ToolTip.SetShowOnDisabled(removeStudentButton, true);
        removeStudentButton.Click += async (_, e) =>
        {
            e.Handled = true;
            var owner = TopLevel.GetTopLevel(this) as Window;
            if (owner is null) return;

            var confirm = new ConfirmDialog(
                "Remove Student",
                $"Remove {item.DisplayName} from this class? They are deleted from the class roster, not just this session.",
                "Remove",
                isDestructive: true);
            if (!await confirm.ShowDialogAsync(owner))
                return;

            // The view model drops the student from the draft itself; reloading here
            // would reset every unsaved P/A mark.
            await _viewModel.RemoveStudentAsync(item.Student);
        };

        return removeStudentButton;
    }

    private static Control BuildStudentInfoBlock(AttendanceItemViewModel item)
    {
        return new TextBlock
        {
            Text = item.DisplayName,
            FontSize = 13.5,
            Foreground = AppTheme.Brush(AppTheme.Ink),
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private static Control BuildAttendanceStateBox(AttendanceItemViewModel item)
    {
        // Plain Button, not ToggleButton: ToggleButton's :checked style paints the theme accent
        // over our colors, which was the stray "selection highlight" on the P/A buttons.
        var stateBtn = AppTheme.Btn("A", "danger", new Thickness(0));
        stateBtn.Width = 36;
        stateBtn.Height = 30;
        stateBtn.FontSize = 12;
        stateBtn.VerticalAlignment = VerticalAlignment.Center;

        void SyncVisuals()
        {
            bool isPresent = item.IsPresent;
            stateBtn.Content = isPresent ? "P" : "A";
            stateBtn.Classes.Remove(isPresent ? "danger" : "primary");
            if (!stateBtn.Classes.Contains(isPresent ? "primary" : "danger"))
                stateBtn.Classes.Add(isPresent ? "primary" : "danger");
        }

        void OnItemChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AttendanceItemViewModel.IsPresent))
                SyncVisuals();
        }

        // Follow the item so "All Present / All Absent" updates rows in place (no list rebuild,
        // so the scroll position is kept). Subscribe only while the row is on screen.
        stateBtn.AttachedToVisualTree += (_, _) =>
        {
            item.PropertyChanged += OnItemChanged;
            SyncVisuals();
        };
        stateBtn.DetachedFromVisualTree += (_, _) => item.PropertyChanged -= OnItemChanged;

        SyncVisuals();

        stateBtn.Click += (_, e) =>
        {
            e.Handled = true;
            item.Toggle();
        };

        return stateBtn;
    }
}