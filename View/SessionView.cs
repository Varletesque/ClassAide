using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

public class SessionView : UserControl
{
    private readonly CourseViewModel _viewModel;

    private Control _emptyStateView = null!;
    private Control _activeCourseView = null!;
    private Control _sessionHistoryView = null!;

    // Active course view fields
    private TextBlock _courseHeaderText = null!;
    private TextBox _studentSearchBox = null!;
    private Button _attendanceTabButton = null!;
    private Button _randomToolsTabButton = null!;
    private Control _attendanceBodyView = null!;
    private Control _randomToolsBodyView = null!;
    private ContentControl _bodyHost = null!;
    private ListBox _studentCardsList = null!;
    private TextBlock _emptyRosterText = null!;

    // Session history view fields
    private TextBlock _historyCourseHeaderText = null!;
    private TextBlock _historyStatsText = null!;
    private WrapPanel _sessionListPanel = null!;

    private bool _showingRandomTools;

    public SessionView(CourseViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = _viewModel;

        _emptyStateView = BuildEmptyState();
        _activeCourseView = BuildMainLayout();
        _sessionHistoryView = BuildSessionHistoryView();

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.AttendanceList.CollectionChanged += OnAttendanceListChanged;

        UpdateActiveView();
    }

    // view state switching
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CourseViewModel.SelectedCourse))
        {
            _studentSearchBox.Text = string.Empty;
            SetActiveTab(showRandomTools: false);
            UpdateActiveView();
        }
    }

    private void OnAttendanceListChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RefreshFilteredStudents();
    }

    private void UpdateActiveView()
    {
        Course? selectedCourse = _viewModel.SelectedCourse;
        if (selectedCourse is null)
        {
            Content = _emptyStateView;
            return;
        }

        // Set the header text for the history view
        _historyCourseHeaderText.Text = $"{selectedCourse.Code} | {selectedCourse.Name}";
        
        // Switch to the history view
        Content = _sessionHistoryView;
        
        // Refresh the list of sessions
        RefreshSessionHistory();
    }

    private void SetActiveTab(bool showRandomTools)
    {
        _showingRandomTools = showRandomTools;
        _bodyHost.Content = _showingRandomTools ? _randomToolsBodyView : _attendanceBodyView;

        _attendanceTabButton.Background = new SolidColorBrush(
            Color.Parse(_showingRandomTools ? "#3A3A3D" : "#2E7D32"));
        _randomToolsTabButton.Background = new SolidColorBrush(
            Color.Parse(_showingRandomTools ? "#2E7D32" : "#3A3A3D"));
    }

    private Control BuildEmptyState()
    {
        return new TextBlock
        {
            Text = "Select a class from the left to begin",
            Foreground = new SolidColorBrush(Color.Parse("#A0A0A0")),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 16
        };
    }

    // -------------------------------------------------------------------------
    // SESSION HISTORY VIEW (NEW)
    // -------------------------------------------------------------------------

    private Control BuildSessionHistoryView()
    {
        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, Auto, *"),
            Background = new SolidColorBrush(Color.Parse("#1E1E1E"))
        };

        // 1. Top Bar
        var topBar = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto, *, Auto"),
            Margin = new Thickness(24, 20)
        };
        
        var backBtn = new Button 
        { 
            Content = "< Back", 
            Background = Brushes.Transparent, 
            Foreground = Brushes.White, // Ensures text is visible
            FontSize = 14
        };
        backBtn.Click += (_, _) => 
        {
            _viewModel.SelectedCourse = null; // Triggers UpdateActiveView to show empty state
        };
        Grid.SetColumn(backBtn, 0);
        topBar.Children.Add(backBtn);

        _historyCourseHeaderText = new TextBlock 
        { 
            FontSize = 20, 
            FontWeight = FontWeight.Bold, 
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(_historyCourseHeaderText, 1);
        topBar.Children.Add(_historyCourseHeaderText);

        var newSessionBtn = new Button
        {
            Content = "+ NEW SESSION",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(16, 8)
        };
        // Switches from History View to the Active Course (Attendance) View
        // Switches from History View to the Active Course (Attendance) View
        newSessionBtn.Click += async (_, _) => 
        {
            var parentWindow = TopLevel.GetTopLevel(this) as Window;
            if (parentWindow is null) return;

            var dialog = new CreateSessionDialog();
            string? chosenDate = await dialog.ShowDialogAsync(parentWindow);
            
            if (chosenDate is not null)
            {
                // 1. Set the view model's date to the chosen date
                _viewModel.SelectedDate = chosenDate;
                
                // 2. Switch to the active course view (Attendance)
                Content = _activeCourseView; 
                SetActiveTab(showRandomTools: false);
            }
        };

        Grid.SetColumn(newSessionBtn, 2);
        topBar.Children.Add(newSessionBtn);
        
        Grid.SetRow(topBar, 0);
        rootGrid.Children.Add(topBar);

        // 2. Header
        var headerPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Margin = new Thickness(24, 0, 24, 16)
        };
        headerPanel.Children.Add(new TextBlock { Text = "Session history", FontSize = 18, FontWeight = FontWeight.Bold, Foreground = Brushes.White });
        
        _historyStatsText = new TextBlock { VerticalAlignment = VerticalAlignment.Bottom, Foreground = Brushes.Gray, FontSize = 13 };
        headerPanel.Children.Add(_historyStatsText);

        Grid.SetRow(headerPanel, 1);
        rootGrid.Children.Add(headerPanel);

        // 3. Scrollable List
        _sessionListPanel = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(24, 0) };
        
        var scrollViewer = new ScrollViewer
        {
            Content = _sessionListPanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        Grid.SetRow(scrollViewer, 2);
        rootGrid.Children.Add(scrollViewer);

        return rootGrid;
    }

    private Control BuildSessionCard(Session session, int presentCount, int absentCount, int lateCount, int groupCount, int pickCount)
    {
        var cardBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#2D2D30")),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Width = 350
        };

        var stack = new StackPanel { Spacing = 12 };

        // Header Row
        var headerRow = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto, *, Auto") };
        
        var dateText = new TextBlock 
        { 
            Text = DateTime.Parse(session.Date).ToString("MMMM d, yyyy"), 
            FontWeight = FontWeight.Bold, 
            Foreground = Brushes.White 
        };
        Grid.SetColumn(dateText, 0);
        headerRow.Children.Add(dateText);

        var sessionDate = DateTime.Parse(session.Date);
        var isToday = sessionDate.Date == DateTime.Today;

        var todayBadge = new Border 
        { 
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(6, 2),
            Margin = new Thickness(10, 0, 0, 0),
            IsVisible = isToday,
            Child = new TextBlock { Text = "Today", Foreground = Brushes.White, FontSize = 11, FontWeight = FontWeight.Bold }
        };
        Grid.SetColumn(todayBadge, 1);
        todayBadge.HorizontalAlignment = HorizontalAlignment.Left;
        todayBadge.VerticalAlignment = VerticalAlignment.Center;
        headerRow.Children.Add(todayBadge);

        var deleteBtn = new Button 
        { 
            Content = "⌧", 
            Background = Brushes.Transparent, 
            Foreground = new SolidColorBrush(Color.Parse("#FF4C4C")),
            FontSize = 16
        };
        deleteBtn.Click += async (_, e) => 
        { 
            e.Handled = true;
            _viewModel.SelectedDate = session.Date; 
            await _viewModel.DeleteAttendanceSessionAsync(); 
            RefreshSessionHistory(); 
        };
        Grid.SetColumn(deleteBtn, 2);
        headerRow.Children.Add(deleteBtn);
        
        stack.Children.Add(headerRow);

        // Row 2: Real Stats
        var statsText = new TextBlock 
        { 
            Text = $"{presentCount} Present | {lateCount} Late | {absentCount} Absent", 
            Foreground = Brushes.LightGray,
            FontSize = 13
        };
        stack.Children.Add(statsText);

        // Row 3: Divider
        stack.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(Color.Parse("#3A3A3D")), Margin = new Thickness(0, 4) });

        // Row 4: Footer Real Stats
        var footerText = new TextBlock 
        { 
            Text = $"Groups: {groupCount} | Picks: {pickCount}", 
            Foreground = Brushes.Gray, 
            FontSize = 12 
        };
        stack.Children.Add(footerText);

        cardBorder.Child = stack;

        // Wrap the card in a transparent Button so the whole thing is clickable
        var cardButton = new Button
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 16, 16),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Content = cardBorder
        };

        cardButton.Click += (_, _) =>
        {
            _viewModel.SelectedDate = session.Date;
            Content = _activeCourseView;
            SetActiveTab(showRandomTools: false); 
        };

        return cardButton;
    }

    private async void RefreshSessionHistory()
    {
        if (_sessionListPanel == null) return;
        
        _sessionListPanel.Children.Clear();

        var sessions = _viewModel.Sessions;
        
        _historyStatsText.Text = $"{sessions.Count} sessions · {_viewModel.Students.Count} students";

        // Loop through each session and load its specific stats
        foreach (var session in sessions)
        {
            // 1. Temporarily set the date so the ViewModel loads the attendance list for this session
            _viewModel.SelectedDate = session.Date;
            
            // 2. Wait for the viewmodel to finish loading the students and groups
            await _viewModel.WaitForPendingLoadsAsync();
            
            // 3. Extract the counts
            int presentCount = _viewModel.AttendanceList.Count(a => a.IsPresent);
            int absentCount = _viewModel.AttendanceList.Count(a => !a.IsPresent);
            
            // Note: Since your Model doesn't have "Late" yet, we will hardcode it to 0 for now.
            // Note: Your ViewModel has Groups, but not "Picks" stored in the database. We can show the group count.
            int lateCount = 0; 
            int groupCount = _viewModel.Groups.Count;
            int pickCount = 0; // Can't retrieve saved picks from DB yet

            // 4. Build the card with the real numbers
            _sessionListPanel.Children.Add(BuildSessionCard(session, presentCount, absentCount, lateCount, groupCount, pickCount));
        }
        
        // Reset the date back to today so the ViewModel isn't stuck on the last session
        _viewModel.SelectedDate = DateTime.Today.ToString("yyyy-MM-dd");
    }

    // -------------------------------------------------------------------------
    // ACTIVE COURSE VIEW (ATTENDANCE & TOOLS)
    // -------------------------------------------------------------------------

    private Control BuildMainLayout()
    {
        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, *"),
            Background = new SolidColorBrush(Color.Parse("#1E1E1E"))
        };

        Control topBar = BuildTopBar();
        Grid.SetRow(topBar, 0);
        rootGrid.Children.Add(topBar);

        _attendanceBodyView = BuildAttendanceBody();
        _randomToolsBodyView = BuildRandomToolsBody();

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
            Background = new SolidColorBrush(Color.Parse("#2D2D30")),
            BorderBrush = new SolidColorBrush(Color.Parse("#3A3A3D")),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(20, 16)
        };

        var topBarStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 12
        };

        topBarStack.Children.Add(BuildTopBarHeaderRow());
        topBarStack.Children.Add(BuildSearchAndAddRow());
        topBarStack.Children.Add(BuildAttendanceActionBar());

        topBarContainer.Child = topBarStack;
        return topBarContainer;
    }

    private Control BuildTopBarHeaderRow()
    {
        var headerGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto, *, Auto")
        };

        // NEW: Back to Section Button
        var backToSectionBtn = new Button
        {
            Content = "< Back to Section",
            Background = Brushes.Transparent,
            Foreground = Brushes.LightGray,
            Padding = new Thickness(0, 0, 16, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        backToSectionBtn.Click += (_, _) =>
        {
            // Go back to the history view
            Content = _sessionHistoryView;
            RefreshSessionHistory();
        };
        Grid.SetColumn(backToSectionBtn, 0);
        headerGrid.Children.Add(backToSectionBtn);

        // Move the Course Header Text to column 1
        _courseHeaderText = new TextBlock
        {
            Text = string.Empty,
            FontSize = 20,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(_courseHeaderText, 1);
        headerGrid.Children.Add(_courseHeaderText);

        // Move the Mode Switcher to column 2
        var modeSwitcher = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };

        _attendanceTabButton = new Button
        {
            Content = "Attendance & Roster",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 6)
        };
        _attendanceTabButton.Click += (_, _) => SetActiveTab(showRandomTools: false);

        _randomToolsTabButton = new Button
        {
            Content = "Random Tools",
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 6)
        };
        _randomToolsTabButton.Click += (_, _) => SetActiveTab(showRandomTools: true);

        modeSwitcher.Children.Add(_attendanceTabButton);
        modeSwitcher.Children.Add(_randomToolsTabButton);

        Grid.SetColumn(modeSwitcher, 2);
        headerGrid.Children.Add(modeSwitcher);

        return headerGrid;
    }

    private Control BuildSearchAndAddRow()
    {
        var actionRow = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto")
        };

        _studentSearchBox = new TextBox
        {
            Watermark = "Search students...", // Fixed from PlaceholderText
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            WatermarkForeground = new SolidColorBrush(Color.Parse("#A0A0A0")), // Fixed from PlaceholderForeground
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 8)
        };
        _studentSearchBox.TextChanged += (_, _) => RefreshFilteredStudents();

        Grid.SetColumn(_studentSearchBox, 0);
        actionRow.Children.Add(_studentSearchBox);

        var addStudentButton = new Button
        {
            Content = "+ ADD STUDENT",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(14, 8),
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        addStudentButton.Click += async (_, _) => await OpenAddStudentDialogAsync();

        Grid.SetColumn(addStudentButton, 1);
        actionRow.Children.Add(addStudentButton);

        return actionRow;
    }

    private Control BuildAttendanceActionBar()
    {
        var barWrap = new WrapPanel
        {
            Orientation = Orientation.Horizontal
        };

        var dateBox = new TextBox
        {
            Width = 125,
            Watermark = "yyyy-MM-dd",
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            WatermarkForeground = new SolidColorBrush(Color.Parse("#A0A0A0")),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 6),
            Margin = new Thickness(0, 0, 8, 4),
            [!TextBox.TextProperty] = new Binding(nameof(CourseViewModel.SelectedDate))
            {
                Mode = BindingMode.TwoWay
            }
        };

        var savedSessionsDropdown = new ComboBox
        {
            Width = 155,
            PlaceholderText = "Saved sessions...",
            ItemsSource = _viewModel.Sessions,
            Margin = new Thickness(0, 0, 12, 4)
        };
        savedSessionsDropdown.SelectionChanged += (_, _) =>
        {
            if (savedSessionsDropdown.SelectedItem is Session chosen)
            {
                _viewModel.SelectedDate = chosen.Date;
            }
        };

        var markAllBtn = CreateToolbarButton("Mark All Present", "#3A3A3D");
        markAllBtn.Click += (_, _) => _viewModel.SetAllAttendance(true);

        var resetBtn = CreateToolbarButton("Reset", "#3A3A3D");
        resetBtn.Click += (_, _) => _viewModel.ResetAttendance();

        var saveBtn = CreateToolbarButton("Save Attendance", "#2E7D32");
        saveBtn.Click += async (_, _) => await _viewModel.SaveAttendanceAsync();

        var deleteSessionBtn = CreateToolbarButton("Delete Session", "#C62828");
        deleteSessionBtn[!Button.IsEnabledProperty] = new Binding(nameof(CourseViewModel.HasSavedSession));
        deleteSessionBtn.Click += async (_, _) => await _viewModel.DeleteAttendanceSessionAsync();

        var unsavedBadge = new TextBlock
        {
            Text = "● Unsaved changes",
            Foreground = new SolidColorBrush(Color.Parse("#FFB74D")),
            FontSize = 12,
            FontWeight = FontWeight.Bold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 4),
            [!Visual.IsVisibleProperty] = new Binding(nameof(CourseViewModel.HasUnsavedChanges))
        };

        barWrap.Children.Add(dateBox);
        barWrap.Children.Add(savedSessionsDropdown);
        barWrap.Children.Add(markAllBtn);
        barWrap.Children.Add(resetBtn);
        barWrap.Children.Add(saveBtn);
        barWrap.Children.Add(deleteSessionBtn);
        barWrap.Children.Add(unsavedBadge);

        return barWrap;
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
            Padding = new Thickness(12, 6),
            Margin = new Thickness(0, 0, 8, 4)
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
        }
    }

    private Control BuildAttendanceBody()
    {
        var bodyContainer = new Grid
        {
            Margin = new Thickness(20, 16)
        };

        _emptyRosterText = new TextBlock
        {
            Text = "No students in this class yet.",
            Foreground = new SolidColorBrush(Color.Parse("#A0A0A0")),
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

        bodyContainer.Children.Add(_studentCardsList);
        return bodyContainer;
    }

    private Control BuildStudentCard(AttendanceItemViewModel item)
    {
        var cardBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 12),
            Margin = new Thickness(0, 0, 0, 8)
        };

        var cardGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto, Auto")
        };

        Control studentInfo = BuildStudentInfoBlock(item);
        Grid.SetColumn(studentInfo, 0);
        cardGrid.Children.Add(studentInfo);

        Control stateBadge = BuildAttendanceStateBox(item, cardBorder);
        Grid.SetColumn(stateBadge, 1);
        cardGrid.Children.Add(stateBadge);

        Control removeButton = BuildRemoveStudentButton(item);
        Grid.SetColumn(removeButton, 2);
        cardGrid.Children.Add(removeButton);

        cardBorder.Child = cardGrid;
        return cardBorder;
    }

    private static Control BuildStudentInfoBlock(AttendanceItemViewModel item)
    {
        var studentInfoStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 2
        };

        studentInfoStack.Children.Add(new TextBlock
        {
            Text = item.DisplayName,
            FontSize = 15,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White
        });

        studentInfoStack.Children.Add(new TextBlock
        {
            Text = item.Student.StudentNumber,
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.Parse("#A0A0A0"))
        });

        return studentInfoStack;
    }

    private static Control BuildAttendanceStateBox(AttendanceItemViewModel item, Border cardBorder)
    {
        var stateText = new TextBlock
        {
            FontSize = 13,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };

        var stateColoredBox = new Border
        {
            Width = 96,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 6),
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = stateText
        };

        UpdateAttendanceStateVisuals(item, stateColoredBox, stateText);

        stateColoredBox.PointerPressed += (_, e) =>
        {
            e.Handled = true;
            item.Toggle();
        };

        void OnItemPropertyChanged(object? _, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(AttendanceItemViewModel.IsPresent))
            {
                UpdateAttendanceStateVisuals(item, stateColoredBox, stateText);
            }
        }

        item.PropertyChanged += OnItemPropertyChanged;
        cardBorder.DetachedFromVisualTree += (_, _) => item.PropertyChanged -= OnItemPropertyChanged;

        return stateColoredBox;
    }

    private Control BuildRemoveStudentButton(AttendanceItemViewModel item)
    {
        var removeStudentButton = new Button
        {
            Content = "[Trash]",
            FontSize = 11,
            Padding = new Thickness(8, 6),
            Background = new SolidColorBrush(Color.Parse("#FF4C4C")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(4),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0),
            [!Button.IsEnabledProperty] = new Binding(nameof(CourseViewModel.CanRemoveStudents))
        };

        removeStudentButton.Click += async (_, e) =>
        {
            e.Handled = true;
            await _viewModel.RemoveStudentAsync(item.Student);
        };

        return removeStudentButton;
    }

    private static void UpdateAttendanceStateVisuals(
        AttendanceItemViewModel item,
        Border stateColoredBox,
        TextBlock stateText)
    {
        if (item.IsPresent)
        {
            stateColoredBox.Background = new SolidColorBrush(Color.Parse("#2E7D32"));
            stateText.Text = "Present";
        }
        else
        {
            stateColoredBox.Background = new SolidColorBrush(Color.Parse("#C62828"));
            stateText.Text = "Absent";
        }
    }

    private Control BuildRandomToolsBody()
    {
        var scrollViewer = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };

        var toolsStack = new StackPanel
        {
            Margin = new Thickness(20, 16),
            Spacing = 16
        };

        toolsStack.Children.Add(BuildRandomPickerCard());
        toolsStack.Children.Add(BuildGroupGeneratorCard());

        scrollViewer.Content = toolsStack;
        return scrollViewer;
    }

    private Control BuildRandomPickerCard()
    {
        var card = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#2D2D30")),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16)
        };

        var stack = new StackPanel { Spacing = 10 };

        stack.Children.Add(new TextBlock
        {
            Text = "Random Student Picker (Present Students)",
            FontSize = 16,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White
        });

        var pickedLabel = new TextBlock
        {
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(Color.Parse("#81C784")),
            [!TextBlock.TextProperty] = new Binding(nameof(CourseViewModel.PickedStudent))
            {
                TargetNullValue = "No student picked yet"
            }
        };
        stack.Children.Add(pickedLabel);

        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8
        };

        var pickBtn = CreateToolbarButton("Pick Random Student", "#2E7D32");
        pickBtn.Click += (_, _) => _viewModel.PickRandomStudent();

        var resetPickerBtn = CreateToolbarButton("Reset Picker", "#3A3A3D");
        resetPickerBtn.Click += (_, _) => _viewModel.ResetPickedStudents();

        buttonRow.Children.Add(pickBtn);
        buttonRow.Children.Add(resetPickerBtn);
        stack.Children.Add(buttonRow);

        card.Child = stack;
        return card;
    }

    private Control BuildGroupGeneratorCard()
    {
        var card = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#2D2D30")),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16)
        };

        var stack = new StackPanel { Spacing = 12 };

        stack.Children.Add(new TextBlock
        {
            Text = "Group Generator (Present Students)",
            FontSize = 16,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White
        });

        var controlsRow = new WrapPanel { Orientation = Orientation.Horizontal };

        var sizeLabel = new TextBlock
        {
            Text = "Group Size:",
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 4)
        };

        var sizeInput = new NumericUpDown
        {
            Minimum = 1,
            Increment = 1,
            Width = 110,
            Margin = new Thickness(0, 0, 12, 4),
            [!NumericUpDown.ValueProperty] = new Binding(nameof(CourseViewModel.GroupSize))
            {
                Mode = BindingMode.TwoWay
            }
        };
        var generateBtn = CreateToolbarButton("Generate", "#2E7D32");
        generateBtn.Click += (_, _) => _viewModel.GenerateGroups();

        var saveGroupsBtn = CreateToolbarButton("Save Groups", "#3A3A3D");
        saveGroupsBtn.Click += async (_, _) => await _viewModel.SaveGroupsAsync();

        var deleteGroupsBtn = CreateToolbarButton("Delete Saved", "#C62828");
        deleteGroupsBtn.Click += async (_, _) => await _viewModel.DeleteGroupsAsync();

        controlsRow.Children.Add(sizeLabel);
        controlsRow.Children.Add(sizeInput);
        controlsRow.Children.Add(generateBtn);
        controlsRow.Children.Add(saveGroupsBtn);
        controlsRow.Children.Add(deleteGroupsBtn);
        stack.Children.Add(controlsRow);

        var groupsItems = new ItemsControl
        {
            ItemsSource = _viewModel.Groups,
            ItemTemplate = new FuncDataTemplate<StudentGroup>((group, _) =>
            {
                if (group is null) return new Border { Height = 0 };
                return BuildGroupCard(group);
            })
        };
        stack.Children.Add(groupsItems);

        card.Child = stack;
        return card;
    }

    private static Control BuildGroupCard(StudentGroup group)
    {
        var groupBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 8),
            Margin = new Thickness(0, 0, 0, 8)
        };

        var groupStack = new StackPanel { Spacing = 4 };
        groupStack.Children.Add(new TextBlock
        {
            Text = group.DisplayName,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White
        });

        string membersText = group.GroupMembers.Count == 0
            ? "No members"
            : string.Join(", ", group.GroupMembers.Select(m => m.ToString()));

        groupStack.Children.Add(new TextBlock
        {
            Text = membersText,
            Foreground = new SolidColorBrush(Color.Parse("#D0D0D0")),
            TextWrapping = TextWrapping.Wrap
        });

        groupBorder.Child = groupStack;
        return groupBorder;
    }

    private void RefreshFilteredStudents()
    {
        if (_studentCardsList is null) return;

        string query = _studentSearchBox?.Text?.Trim().ToLowerInvariant() ?? string.Empty;

        if (string.IsNullOrEmpty(query))
        {
            _studentCardsList.ItemsSource = _viewModel.AttendanceList;
            _emptyRosterText.Text = "No students in this class yet.";
            _emptyRosterText.IsVisible = _viewModel.AttendanceList.Count == 0;
            return;
        }

        List<AttendanceItemViewModel> filtered = _viewModel.AttendanceList
            .Where(item =>
                item.DisplayName.ToLowerInvariant().Contains(query) ||
                item.Student.StudentNumber.ToLowerInvariant().Contains(query))
            .ToList();

        _studentCardsList.ItemsSource = filtered;
        _emptyRosterText.Text = "No matching students found.";
        _emptyRosterText.IsVisible = filtered.Count == 0;
    }
}