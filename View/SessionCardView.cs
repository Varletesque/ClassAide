using System;
using System.Collections.Generic;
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

public class SessionCardView : UserControl
{
    private readonly CourseViewModel _viewModel;
    private readonly Action _onBackToHistory;
    private readonly Action _onSaveAndClose;

    private Control _attendanceBodyView = null!;
    private Control _randomToolsBodyView = null!;
    private ContentControl _bodyHost = null!;
    
    private TextBlock _courseHeaderText = null!;
    private Button _attendanceTabButton = null!;
    private Button _randomToolsTabButton = null!;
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
        _randomToolsBodyView = BuildRandomToolsBody();
        
        Content = BuildMainLayout();
        
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        this.DetachedFromVisualTree += (_, _) => _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        
        UpdateHeaderDate();
        SetActiveTab(showRandomTools: false);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CourseViewModel.SelectedDate))
        {
            UpdateHeaderDate();
        }
        else if (e.PropertyName == nameof(CourseViewModel.AttendanceList))
        {
            RefreshStudentList();
        }
    }

    private void UpdateHeaderDate()
    {
        if (_courseHeaderText != null && DateTime.TryParse(_viewModel.SelectedDate, out var date))
        {
            _courseHeaderText.Text = date.ToString("MMMM d, yyyy");
        }
    }

    private void SetActiveTab(bool showRandomTools)
    {
        if (_bodyHost == null) return;
        
        _bodyHost.Content = showRandomTools ? _randomToolsBodyView : _attendanceBodyView;

        _attendanceTabButton.BorderBrush = new SolidColorBrush(
            Color.Parse(showRandomTools ? "#3A3A3D" : "#2E7D32"));
        _attendanceTabButton.Foreground = showRandomTools ? Brushes.Gray : Brushes.White;

        _randomToolsTabButton.BorderBrush = new SolidColorBrush(
            Color.Parse(showRandomTools ? "#2E7D32" : "#3A3A3D"));
        _randomToolsTabButton.Foreground = showRandomTools ? Brushes.White : Brushes.Gray;
    }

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
            Padding = new Thickness(24, 16)
        };

        var topBarStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 16
        };

        topBarStack.Children.Add(BuildTopBarHeaderRow());
        topBarStack.Children.Add(BuildTabsRow());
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

        var backToSectionBtn = new Button
        {
            Content = "< Back to Section",
            Background = Brushes.Transparent,
            Foreground = Brushes.LightGray,
            Padding = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 13
        };
        backToSectionBtn.Click += (_, _) => _onBackToHistory();
        Grid.SetColumn(backToSectionBtn, 0);
        headerGrid.Children.Add(backToSectionBtn);

        _courseHeaderText = new TextBlock
        {
            Text = string.Empty,
            FontSize = 18,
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
            CornerRadius = new CornerRadius(4),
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
            Spacing = 24,
            Margin = new Thickness(0, 10, 0, 0)
        };

        _attendanceTabButton = new Button
        {
            Content = "ATTENDANCE",
            Background = Brushes.Transparent,
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            FontSize = 12,
            Padding = new Thickness(0, 0, 0, 6),
            BorderThickness = new Thickness(0, 0, 0, 2),
            BorderBrush = new SolidColorBrush(Color.Parse("#2E7D32"))
        };
        _attendanceTabButton.Click += (_, _) => SetActiveTab(showRandomTools: false);

        _randomToolsTabButton = new Button
        {
            Content = "GROUP MAKER",
            Background = Brushes.Transparent,
            Foreground = Brushes.Gray,
            FontWeight = FontWeight.Bold,
            FontSize = 12,
            Padding = new Thickness(0, 0, 0, 6),
            BorderThickness = new Thickness(0, 0, 0, 2),
            BorderBrush = Brushes.Transparent
        };
        _randomToolsTabButton.Click += (_, _) => SetActiveTab(showRandomTools: true);

        var pickerTabButton = new Button
        {
            Content = "PICKER",
            Background = Brushes.Transparent,
            Foreground = Brushes.Gray,
            FontWeight = FontWeight.Bold,
            FontSize = 12,
            Padding = new Thickness(0, 0, 0, 6),
            BorderThickness = new Thickness(0, 0, 0, 2),
            BorderBrush = Brushes.Transparent
        };
        pickerTabButton.Click += (_, _) => SetActiveTab(showRandomTools: true); 

        tabsStack.Children.Add(_attendanceTabButton);
        tabsStack.Children.Add(_randomToolsTabButton);
        tabsStack.Children.Add(pickerTabButton);

        return tabsStack;
    }

    private Control BuildAttendanceActionBar()
    {
        var actionGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto, *, Auto"),
            Margin = new Thickness(0, 8, 0, 0)
        };

        var leftButtons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        
        var markAllPresentBtn = CreateToolbarButton("All Present", "#3A3A3D");
        markAllPresentBtn.Click += (_, _) => { _viewModel.SetAllAttendance(true); RefreshStudentList(); };
        
        var markAllAbsentBtn = CreateToolbarButton("All Absent", "#3A3A3D");
        markAllAbsentBtn.Click += (_, _) => { _viewModel.SetAllAttendance(false); RefreshStudentList(); };

        leftButtons.Children.Add(markAllPresentBtn);
        leftButtons.Children.Add(markAllAbsentBtn);
        Grid.SetColumn(leftButtons, 0);
        actionGrid.Children.Add(leftButtons);

        _studentCountText = new TextBlock
        {
            Foreground = Brushes.Gray,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 0, 16, 0),
            [!TextBlock.TextProperty] = new Binding(nameof(CourseViewModel.AttendanceList) + ".Count")
            {
                StringFormat = "{0} students"
            }
        };

        Grid.SetColumn(_studentCountText, 1);
        actionGrid.Children.Add(_studentCountText);

        var addStudentBtn = CreateToolbarButton("+ ADD STUDENT", "#3A3A3D");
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
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(12, 6),
            FontSize = 12
        };
    }

        private async System.Threading.Tasks.Task OpenAddStudentDialogAsync()
    {
        Course? selectedCourse = _viewModel.SelectedCourse;
        if (selectedCourse is null) return;

        var parentWindow = TopLevel.GetTopLevel(this) as Window;
        if (parentWindow is null) return;

        // 1. Open the dialog. It saves to the DB when you click Add.
        var dialog = new StudentManagementDialog(selectedCourse, _viewModel);
        bool saved = await dialog.ShowDialogAsync(parentWindow);

        if (saved)
        {
            _viewModel.StatusMessage = $"Students updated for {selectedCourse.Code}";
            
            // 2. Wait for the dialog's DB saves to finish
            await _viewModel.WaitForPendingLoadsAsync();
            
            // 3. Tell the ViewModel to rebuild the AttendanceList for this specific date
            await _viewModel.LoadAttendanceAsync();
            await _viewModel.WaitForPendingLoadsAsync();
            
            // 4. Force the UI to rebuild
            RefreshStudentList();
        }
    }

       private void RefreshStudentList()
    {
        if (_studentCardsList == null) return;

        // Setting ItemsSource to null forces Avalonia to drop the old items entirely
        _studentCardsList.ItemsSource = null;
        
        // Set it back to the newly populated list
        _studentCardsList.ItemsSource = _viewModel.AttendanceList;
        
        // Update the "No students in this class yet" text
        if (_emptyRosterText != null)
        {
            _emptyRosterText.IsVisible = _viewModel.AttendanceList.Count == 0;
        }
    }

    private Control BuildAttendanceBody()
    {
        var bodyContainer = new Grid
        {
            RowDefinitions = new RowDefinitions("*, Auto"),
            Margin = new Thickness(24, 16)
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

        Grid.SetRow(_studentCardsList, 0);
        bodyContainer.Children.Add(_studentCardsList);

        var footerGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto"),
            Margin = new Thickness(0, 16, 0, 0)
        };

        var legendText = new TextBlock
        {
            Text = "P Present  ·  A Absent",
            Foreground = Brushes.Gray,
            FontSize = 11,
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
            CornerRadius = new CornerRadius(4),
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

        Grid.SetRow(footerGrid, 1);
        bodyContainer.Children.Add(footerGrid);

        return bodyContainer;
    }

    private Control BuildStudentCard(AttendanceItemViewModel item)
    {
        var cardBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#2D2D30")),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(14, 10),
            Margin = new Thickness(0, 0, 0, 4)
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

    private Control BuildRemoveStudentButton(AttendanceItemViewModel item)
    {
        var removeStudentButton = new Button
        {
            Content = "⌧",
            FontSize = 14,
            Padding = new Thickness(8, 4),
            Background = Brushes.Transparent,
            Foreground = new SolidColorBrush(Color.Parse("#FF4C4C")),
            CornerRadius = new CornerRadius(4),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0),
            [!Button.IsEnabledProperty] = new Binding(nameof(CourseViewModel.CanRemoveStudents))
        };

                removeStudentButton.Click += async (_, e) =>
        {
            e.Handled = true;
            
            // 1. Remove the student from the course in the database
            await _viewModel.RemoveStudentAsync(item.Student);
            
            // 2. Wait for the ViewModel's background tasks to finish
            await _viewModel.WaitForPendingLoadsAsync();
            
            // 3. Tell the ViewModel to rebuild the AttendanceList for this specific date
            await _viewModel.LoadAttendanceAsync();
            await _viewModel.WaitForPendingLoadsAsync();
            
            // 4. Force the UI to rebuild
            RefreshStudentList();
        };

        return removeStudentButton;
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
            FontSize = 13,
            Foreground = Brushes.White
        });

        return studentInfoStack;
    }

    private Control BuildAttendanceStateBox(AttendanceItemViewModel item, Border cardBorder)
    {
        var stateStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            VerticalAlignment = VerticalAlignment.Center
        };

        Button CreateStateButton(string label)
        {
            return new Button
            {
                Content = label,
                Width = 28,
                Height = 28,
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(4),
                FontSize = 11,
                FontWeight = FontWeight.Bold,
                Foreground = Brushes.White,
                Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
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
                aBtn.Background = new SolidColorBrush(Color.Parse("#3A3A3D"));
            }
            else
            {
                pBtn.Background = new SolidColorBrush(Color.Parse("#3A3A3D"));
                aBtn.Background = new SolidColorBrush(Color.Parse("#C62828"));
            }
        }

        UpdateVisuals();

        pBtn.Click += (_, e) => { e.Handled = true; item.IsPresent = true; UpdateVisuals(); RefreshStudentList(); };
        aBtn.Click += (_, e) => { e.Handled = true; item.IsPresent = false; UpdateVisuals(); RefreshStudentList(); };

        stateStack.Children.Add(pBtn);
        stateStack.Children.Add(aBtn);

        return stateStack;
    }

    private Control BuildRandomToolsBody()
    {
        var scrollViewer = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };

        var toolsStack = new StackPanel
        {
            Margin = new Thickness(24, 16),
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
}