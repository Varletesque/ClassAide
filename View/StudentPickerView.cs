using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

public class StudentPickerView : UserControl
{
    private readonly CourseViewModel _viewModel;
    private StackPanel _recentPicksPanel = null!;
    private TextBlock _pickedLabel = null!;
    private NumericUpDown _pointsInput = null!;
    
    private Button _confirmBtn = null!;
    private Student? _currentlyPickedStudent = null;

    private readonly List<Student> _recentPicks = new();
    private readonly Dictionary<int, int> _studentPoints = new();

    public StudentPickerView(CourseViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = _viewModel;

        Content = BuildLayout();

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        this.DetachedFromVisualTree += (_, _) => _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

        ResetPickerState();
        RefreshRecentPicks();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CourseViewModel.SelectedDate) || 
            e.PropertyName == nameof(CourseViewModel.AttendanceList))
        {
            _studentPoints.Clear();
            _recentPicks.Clear();
            ResetPickerState();
            RefreshRecentPicks();
        }
    }

    private Control BuildLayout()
    {
        var rootGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("2*, 1*"),
            Margin = new Thickness(24, 16),
            ColumnSpacing = 24
        };

        var mainArea = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 20
        };

        _pickedLabel = new TextBlock
        {
            Text = "READY",
            FontSize = 32,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };

        var cardContent = new StackPanel
        {
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        
        cardContent.Children.Add(new TextBlock
        {
            Text = "RANDOM STUDENT",
            FontSize = 12,
            Foreground = Brushes.Gray,
            HorizontalAlignment = HorizontalAlignment.Center
        });
        
        cardContent.Children.Add(_pickedLabel);

        var pickerCard = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#2D2D30")),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(40, 60, 40, 60),
            Width = 480,
            Child = cardContent
        };

        mainArea.Children.Add(pickerCard);

        var pointsRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        
        pointsRow.Children.Add(new TextBlock 
        { 
            Text = "Points to award:", 
            Foreground = Brushes.LightGray, 
            VerticalAlignment = VerticalAlignment.Center 
        });

        _pointsInput = new NumericUpDown
        {
            Value = 1,
            Minimum = 1,
            Maximum = 100,
            Increment = 1,
            Width = 100,
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White
        };
        pointsRow.Children.Add(_pointsInput);
        
        mainArea.Children.Add(pointsRow);

        var buttonsRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var pickBtn = new Button
        {
            Content = "PICK RANDOM STUDENT",
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(24, 12)
        };
        pickBtn.Click += (_, _) => PickRandomStudent();
        
        _confirmBtn = new Button
        {
            Content = "CONFIRM & AWARD",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(24, 12),
            IsEnabled = false
        };
        _confirmBtn.Click += (_, _) => ConfirmAndAwardPoints();

        buttonsRow.Children.Add(pickBtn);
        buttonsRow.Children.Add(_confirmBtn);
        
        mainArea.Children.Add(buttonsRow);

        Grid.SetColumn(mainArea, 0);
        rootGrid.Children.Add(mainArea);

        var sidebar = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#252526")),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(20)
        };

        var sidebarStack = new StackPanel { Spacing = 16 };
        
        sidebarStack.Children.Add(new TextBlock
        {
            Text = "RECENT PICKS",
            FontWeight = FontWeight.Bold,
            FontSize = 13,
            Foreground = Brushes.LightGray
        });

        _recentPicksPanel = new StackPanel { Spacing = 12 };
        
        var scrollViewer = new ScrollViewer
        {
            Content = _recentPicksPanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = 400
        };
        sidebarStack.Children.Add(scrollViewer);
        sidebar.Child = sidebarStack;

        Grid.SetColumn(sidebar, 1);
        rootGrid.Children.Add(sidebar);

        return rootGrid;
    }

    private void PickRandomStudent()
    {
        var presentStudents = _viewModel.AttendanceList
            .Where(a => a.IsPresent)
            .Select(a => a.Student)
            .ToList();

        if (presentStudents.Count == 0)
        {
            _pickedLabel.Text = "NO PRESENT STUDENTS";
            return;
        }

        var rng = new Random();
        _currentlyPickedStudent = presentStudents[rng.Next(presentStudents.Count)];

        _pickedLabel.Text = $"{_currentlyPickedStudent.FirstName} {_currentlyPickedStudent.LastName}".ToUpperInvariant();
        _confirmBtn.IsEnabled = true;
    }

    private void ConfirmAndAwardPoints()
    {
        if (_currentlyPickedStudent == null) return;

        int pointsToAward = (int)(_pointsInput.Value ?? 1);

        if (_studentPoints.ContainsKey(_currentlyPickedStudent.ID))
        {
            _studentPoints[_currentlyPickedStudent.ID] += pointsToAward;
        }
        else
        {
            _studentPoints[_currentlyPickedStudent.ID] = pointsToAward;
        }

        _recentPicks.RemoveAll(s => s.ID == _currentlyPickedStudent.ID);
        _recentPicks.Insert(0, _currentlyPickedStudent); 
        
        if (_recentPicks.Count > 10) 
        {
            _recentPicks.RemoveAt(10);
        }

        ResetPickerState();
        RefreshRecentPicks();
    }

    private void ResetPickerState()
    {
        _currentlyPickedStudent = null;
        _pickedLabel.Text = "READY";
        _confirmBtn.IsEnabled = false;
        _pointsInput.Value = 1;
    }

    private void RefreshRecentPicks()
    {
        if (_recentPicksPanel == null) return;
        _recentPicksPanel.Children.Clear();

        if (_recentPicks.Count == 0)
        {
            _recentPicksPanel.Children.Add(new TextBlock { Text = "No picks yet", Foreground = Brushes.Gray, FontSize = 13 });
            return;
        }

        foreach (var student in _recentPicks)
        {
            var rowGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*, Auto"),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var logStack = new StackPanel { Spacing = 2 };
            
            logStack.Children.Add(new TextBlock
            {
                Text = $"{student.FirstName} {student.LastName}",
                FontSize = 13,
                Foreground = Brushes.White
            });
            
            logStack.Children.Add(new TextBlock
            {
                Text = DateTime.Now.ToString("h:mm tt"),
                FontSize = 11,
                Foreground = Brushes.Gray
            });

            Grid.SetColumn(logStack, 0);
            rowGrid.Children.Add(logStack);

            int currentPoints = _studentPoints.ContainsKey(student.ID) ? _studentPoints[student.ID] : 0;
            var pointsBadge = new Border
            {
                Background = new SolidColorBrush(Color.Parse("#2E7D32")),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(8, 4),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = $"{currentPoints} pt{(currentPoints != 1 ? "s" : "")}",
                    FontSize = 12,
                    FontWeight = FontWeight.Bold,
                    Foreground = Brushes.White
                }
            };
            Grid.SetColumn(pointsBadge, 1);
            rowGrid.Children.Add(pointsBadge);

            _recentPicksPanel.Children.Add(rowGrid);
        }
    }
}