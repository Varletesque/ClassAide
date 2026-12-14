using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

namespace ClassAideApp.View;

public class StudentPickerView : UserControl
{
    private readonly record struct RecentPickEntry(Student Student, int Points, DateTime PickedAt);

    private readonly ClassViewModel _viewModel;
    private readonly Random _rng = new();

    private StackPanel _recentPicksPanel = null!;
    private Border _pickerCard = null!;
    private Border _spotlightBadge = null!;
    private TextBlock _spotlightBadgeText = null!;
    private TextBlock _pickedLabel = null!;
    private TextBlock _subStatusLabel = null!;
    private NumericUpDown _pointsInput = null!;
    private Button _confirmBtn = null!;
    private Student? _currentlyPickedStudent;

    private readonly List<RecentPickEntry> _recentPicks = new();
    private readonly Dictionary<int, int> _studentPoints = new();

    public StudentPickerView(ClassViewModel viewModel)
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
        if (e.PropertyName is nameof(ClassViewModel.SelectedDate) or nameof(ClassViewModel.SelectedCourse))
        {
            Dispatcher.UIThread.Post(() =>
            {
                _studentPoints.Clear();
                _recentPicks.Clear();
                ResetPickerState();
                RefreshRecentPicks();
            });
        }
    }

    private Control BuildLayout()
    {
        var rootGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, 300"),
            Margin = new Thickness(28, 18),
            ColumnSpacing = 24
        };

        var mainArea = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 18
        };

        _spotlightBadgeText = new TextBlock
        {
            Text = "Selected for Recitation",
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
            Foreground = new SolidColorBrush(Color.Parse("#4ADE80")),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _spotlightBadge = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#1B3A24")),
            BorderBrush = new SolidColorBrush(Color.Parse("#2E7D32")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(14, 5),
            HorizontalAlignment = HorizontalAlignment.Center,
            IsVisible = false,
            Child = _spotlightBadgeText
        };

        _pickedLabel = new TextBlock
        {
            Text = "READY",
            FontSize = 30,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        };

        _subStatusLabel = new TextBlock
        {
            Text = "Pick a present student for recitation",
            FontSize = 13.5,
            Foreground = new SolidColorBrush(Color.Parse("#8E9299")),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };

        var cardContent = new StackPanel
        {
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        cardContent.Children.Add(_spotlightBadge);
        cardContent.Children.Add(_pickedLabel);
        cardContent.Children.Add(_subStatusLabel);

        _pickerCard = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#222226")),
            BorderBrush = new SolidColorBrush(Color.Parse("#404540")),
            BorderThickness = new Thickness(1.25),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(48, 28),
            MinWidth = 460,
            MaxWidth = 720,
            Child = cardContent
        };

        mainArea.Children.Add(_pickerCard);

        var pointsRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        pointsRow.Children.Add(new TextBlock
        {
            Text = "Points to award:",
            Foreground = new SolidColorBrush(Color.Parse("#D1D5DB")),
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 13.5
        });

        _pointsInput = new NumericUpDown
        {
            Value = 1,
            Minimum = 1,
            Maximum = 100,
            Increment = 1,
            Width = 110,
            Background = new SolidColorBrush(Color.Parse("#323237")),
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
            Background = new SolidColorBrush(Color.Parse("#323237")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(20, 11),
            FontSize = 12
        };
        pickBtn.Click += (_, _) => PickRandomStudent();

        _confirmBtn = new Button
        {
            Content = "CONFIRM & AWARD",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(20, 11),
            FontSize = 12,
            IsEnabled = false
        };
        _confirmBtn.Click += async (_, _) => await ConfirmAndAwardPointsAsync();

        buttonsRow.Children.Add(pickBtn);
        buttonsRow.Children.Add(_confirmBtn);

        mainArea.Children.Add(buttonsRow);

        Grid.SetColumn(mainArea, 0);
        rootGrid.Children.Add(mainArea);

        var sidebar = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#222226")),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(18)
        };

        var sidebarStack = new StackPanel { Spacing = 14 };

        sidebarStack.Children.Add(new TextBlock
        {
            Text = "RECENT PICKS",
            FontWeight = FontWeight.Bold,
            FontSize = 12,
            LetterSpacing = 0.5,
            Foreground = new SolidColorBrush(Color.Parse("#D1D5DB"))
        });

        _recentPicksPanel = new StackPanel { Spacing = 10 };

        var scrollViewer = new ScrollViewer
        {
            Content = _recentPicksPanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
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
            _currentlyPickedStudent = null;
            _spotlightBadge.IsVisible = false;
            _pickedLabel.Text = "NO PRESENT STUDENTS";
            _subStatusLabel.Text = "Mark students as Present in Attendance first";
            _confirmBtn.IsEnabled = false;
            return;
        }

        _currentlyPickedStudent = presentStudents[_rng.Next(presentStudents.Count)];
        _spotlightBadge.IsVisible = true;
        _pickedLabel.Text = $"{_currentlyPickedStudent.LastName}, {_currentlyPickedStudent.FirstName}";

        string studentNo = _currentlyPickedStudent.StudentNumber?.Trim() ?? string.Empty;
        string courseCode = _viewModel.SelectedCourse?.Code?.Trim() ?? string.Empty;

        if (!string.IsNullOrEmpty(studentNo) && !string.IsNullOrEmpty(courseCode))
            _subStatusLabel.Text = $"Student No. {studentNo} · {courseCode}";
        else if (!string.IsNullOrEmpty(studentNo))
            _subStatusLabel.Text = $"Student No. {studentNo}";
        else
            _subStatusLabel.Text = courseCode;

        _confirmBtn.IsEnabled = true;
    }

    private async System.Threading.Tasks.Task ConfirmAndAwardPointsAsync()
    {
        if (_currentlyPickedStudent == null) return;

        var pickedStudent = _currentlyPickedStudent;
        int pointsToAward = (int)(_pointsInput.Value ?? 1);

        _studentPoints[pickedStudent.ID] =
            (_studentPoints.TryGetValue(pickedStudent.ID, out int prev) ? prev : 0) + pointsToAward;

        _recentPicks.RemoveAll(p => p.Student.ID == pickedStudent.ID);
        _recentPicks.Insert(0, new RecentPickEntry(pickedStudent, pointsToAward, DateTime.Now));

        if (_recentPicks.Count > 10)
        {
            _recentPicks.RemoveAt(10);
        }

        if (_viewModel.SelectedCourse is { } course)
        {
            string date = string.IsNullOrWhiteSpace(_viewModel.SelectedDate)
                ? DateTime.Today.ToString("yyyy-MM-dd")
                : _viewModel.SelectedDate.Trim();

            string summary = $"Awarded {pointsToAward} pt{(pointsToAward != 1 ? "s" : "")} to {pickedStudent.LastName}, {pickedStudent.FirstName}";
            await _viewModel.History.RecordAsync(course.ID, date, "Recitation", summary);
        }

        _viewModel.StatusMessage = $"Awarded {pointsToAward} pt{(pointsToAward != 1 ? "s" : "")} to {pickedStudent.LastName}, {pickedStudent.FirstName}";

        ResetPickerState();
        RefreshRecentPicks();
    }

    private void ResetPickerState()
    {
        _currentlyPickedStudent = null;
        _spotlightBadge.IsVisible = false;
        _pickedLabel.Text = "READY";
        _subStatusLabel.Text = "Pick a present student for recitation";
        _confirmBtn.IsEnabled = false;
        _pointsInput.Value = 1;
    }

    private void RefreshRecentPicks()
    {
        if (_recentPicksPanel == null) return;
        _recentPicksPanel.Children.Clear();

        if (_recentPicks.Count == 0)
        {
            _recentPicksPanel.Children.Add(new TextBlock
            {
                Text = "No picks yet",
                Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
                FontSize = 13
            });
            return;
        }

        foreach (var entry in _recentPicks)
        {
            var rowGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*, Auto"),
                Margin = new Thickness(0, 0, 0, 6)
            };

            var logStack = new StackPanel { Spacing = 2 };

            logStack.Children.Add(new TextBlock
            {
                Text = $"{entry.Student.FirstName} {entry.Student.LastName}",
                FontSize = 13,
                Foreground = Brushes.White
            });

            logStack.Children.Add(new TextBlock
            {
                Text = entry.PickedAt.ToString("h:mm tt"),
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.Parse("#9CA3AF"))
            });

            Grid.SetColumn(logStack, 0);
            rowGrid.Children.Add(logStack);

            int totalPoints = _studentPoints.TryGetValue(entry.Student.ID, out int pts) ? pts : entry.Points;
            var pointsBadge = new Border
            {
                Background = new SolidColorBrush(Color.Parse("#2E7D32")),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 4),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = $"{totalPoints} pt{(totalPoints != 1 ? "s" : "")}",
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
