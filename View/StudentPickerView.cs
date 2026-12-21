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

    private DispatcherTimer? _shuffleTimer;
    private DispatcherTimer? _slideTimer;
    private bool _isShuffling;
    private bool _isAwarding;
    private int _shuffleStep;
    private int _totalShuffleSteps;
    private Student? _targetStudent;
    private List<Student> _shufflePool = new();

    private StackPanel _recentPicksPanel = null!;
    private Border _pickerCard = null!;
    private Border _spotlightBadge = null!;
    private TextBlock _spotlightBadgeText = null!;
    private TranslateTransform _pickedTextTransform = null!;
    private TextBlock _pickedLabel = null!;
    private TextBlock _subStatusLabel = null!;
    private NumericUpDown _pointsInput = null!;
    private Button _pickBtn = null!;
    private Button _confirmBtn = null!;
    private Button _resetPoolBtn = null!;
    private readonly HashSet<int> _awardedIds = new();
    private Student? _currentlyPickedStudent;

    private double _slideOffsetX;
    private double _slideTargetX;

    private readonly List<RecentPickEntry> _recentPicks = new();
    private readonly Dictionary<int, int> _studentPoints = new();

    private string? _stateKey;

    public StudentPickerView(ClassViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = _viewModel;

        Content = BuildLayout();

        // Subscribe on attach (not in the constructor): SessionCardView swaps this view in and
        // out of the tree, and a constructor-only subscription is lost after the first detach.
        AttachedToVisualTree += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;

            // The course or date may have changed while this view was off screen.
            if (_stateKey != CurrentKey())
                ResetForNewContext();
            else
                PruneStaleStudents();
        };

        DetachedFromVisualTree += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            StopShuffleAnimation(resetButtons: true);
        };

        ResetPickerState();
        RefreshRecentPicks();
        _stateKey = CurrentKey();
    }

    private string CurrentKey()
        => $"{_viewModel.SelectedCourse?.ID}|{_viewModel.SelectedDate?.Trim()}";

    private void ResetForNewContext()
    {
        _stateKey = CurrentKey();
        StopShuffleAnimation(resetButtons: true);
        _studentPoints.Clear();
        _recentPicks.Clear();
        _awardedIds.Clear();
        ResetPickerState();
        RefreshRecentPicks();
    }

    private void PruneStaleStudents()
    {
        var rosterIds = _viewModel.Students?.Select(s => s.ID).ToHashSet() ?? new HashSet<int>();
        _awardedIds.RemoveWhere(id => !rosterIds.Contains(id));

        foreach (var id in _studentPoints.Keys.Where(id => !rosterIds.Contains(id)).ToList())
            _studentPoints.Remove(id);

        _recentPicks.RemoveAll(p => !rosterIds.Contains(p.Student.ID));

        if (_currentlyPickedStudent is { } picked && !rosterIds.Contains(picked.ID))
        {
            _currentlyPickedStudent = null;
            _confirmBtn.IsEnabled = false;
        }

        RefreshRecentPicks();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ClassViewModel.SelectedDate) or nameof(ClassViewModel.SelectedCourse))
        {
            // Only reset when the course or date really changed, so a repeated notification keeps the picks.
            Dispatcher.UIThread.Post(() =>
            {
                if (_stateKey != CurrentKey())
                    ResetForNewContext();
                else
                    PruneStaleStudents();
            });
        }
        else if (e.PropertyName is nameof(ClassViewModel.Students) or nameof(ClassViewModel.AttendanceList))
        {
            Dispatcher.UIThread.Post(PruneStaleStudents);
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
            Foreground = AppTheme.Brush(AppTheme.AccentInk),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _spotlightBadge = new Border
        {
            Background = AppTheme.Brush(AppTheme.AccentSoft),
            BorderBrush = AppTheme.Brush(AppTheme.Accent),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(14, 5),
            HorizontalAlignment = HorizontalAlignment.Center,
            IsVisible = false,
            Child = _spotlightBadgeText
        };

        _pickedTextTransform = new TranslateTransform(0, 0);

        _pickedLabel = new TextBlock
        {
            Text = "READY",
            FontSize = 30,
            FontWeight = FontWeight.Bold,
            Foreground = AppTheme.Brush(AppTheme.Ink),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            RenderTransform = _pickedTextTransform
        };

        var carouselViewport = new Border
        {
            ClipToBounds = true,
            Padding = new Thickness(48, 2),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = _pickedLabel
        };

        _subStatusLabel = new TextBlock
        {
            Text = "Pick a present student for recitation",
            FontSize = 13.5,
            Foreground = AppTheme.Brush("#8FB3A8"),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };

        var cardContent = new StackPanel
        {
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        cardContent.Children.Add(_spotlightBadge);
        cardContent.Children.Add(carouselViewport);
        cardContent.Children.Add(_subStatusLabel);

        _pickerCard = new Border
        {
            Background = AppTheme.Brush("#0D1915"),
            BorderBrush = AppTheme.Brush("#2F5248"),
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
            Foreground = AppTheme.Brush("#D3EBE3"),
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
            Background = AppTheme.Brush(AppTheme.Field),
            Foreground = AppTheme.Brush(AppTheme.Ink)
        };
        pointsRow.Children.Add(_pointsInput);

        mainArea.Children.Add(pointsRow);

        var buttonsRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        _pickBtn = AppTheme.Btn("PICK RANDOM STUDENT", "secondary", new Thickness(20, 11));
        _pickBtn.FontSize = 12;
        _pickBtn.Click += (_, _) => StartShuffleAnimation();

        _confirmBtn = AppTheme.Btn("CONFIRM & AWARD", "primary", new Thickness(20, 11));
        _confirmBtn.FontSize = 12;
        _confirmBtn.IsEnabled = false;
        _confirmBtn.Click += async (_, _) => await ConfirmAndAwardPointsAsync();

        _resetPoolBtn = AppTheme.Btn("RESET POOL", "ghost", new Thickness(14, 11));
        _resetPoolBtn.FontSize = 12;
        ToolTip.SetTip(_resetPoolBtn, "Make every present student eligible to be picked again");
        _resetPoolBtn.Click += (_, _) =>
        {
            _awardedIds.Clear();
            _viewModel.ResetPickedStudents();
            ResetPickerState();
            _viewModel.StatusMessage = "Reset picker";
        };

        buttonsRow.Children.Add(_pickBtn);
        buttonsRow.Children.Add(_confirmBtn);
        buttonsRow.Children.Add(_resetPoolBtn);

        mainArea.Children.Add(buttonsRow);

        Grid.SetColumn(mainArea, 0);
        rootGrid.Children.Add(mainArea);

        var sidebar = new Border
        {
            Background = AppTheme.Brush("#0D1915"),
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
            Foreground = AppTheme.Brush("#D3EBE3")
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

    private void StartShuffleAnimation()
    {
        if (_isShuffling || _isAwarding) return;

        var allPresent = _viewModel.AttendanceList
            .Where(a => a.IsPresent)
            .Select(a => a.Student)
            .ToList();

        // Students already awarded this session sit out until the pool is reset.
        var presentStudents = allPresent.Where(st => !_awardedIds.Contains(st.ID)).ToList();

        if (presentStudents.Count == 0)
        {
            _currentlyPickedStudent = null;
            _spotlightBadge.IsVisible = false;
            _pickedLabel.Text = allPresent.Count == 0 ? "NO PRESENT STUDENTS" : "EVERYONE HAS BEEN PICKED";
            _subStatusLabel.Text = allPresent.Count == 0
                ? "Mark students as Present in Attendance first"
                : "Press RESET POOL to start a new round";
            _pickerCard.BorderBrush = AppTheme.Brush("#2F5248");
            _confirmBtn.IsEnabled = false;
            SetOffsetX(0);
            return;
        }

        StopShuffleAnimation(resetButtons: false);

        _isShuffling = true;
        _currentlyPickedStudent = null;
        _shufflePool = presentStudents;
        _targetStudent = presentStudents[_rng.Next(presentStudents.Count)];
        _shuffleStep = 0;
        _totalShuffleSteps = Math.Max(14, Math.Min(26, presentStudents.Count * 4 + 12));

        _pickBtn.IsEnabled = false;
        _confirmBtn.IsEnabled = false;
        _pointsInput.IsEnabled = false;

        _spotlightBadge.IsVisible = true;
        _spotlightBadge.Background = AppTheme.Brush("#12332D");
        _spotlightBadge.BorderBrush = AppTheme.Brush("#2F5248");
        _spotlightBadgeText.Foreground = AppTheme.Brush("#99F6E4");
        _spotlightBadgeText.Text = "Shuffling Present Students...";
        _pickerCard.BorderBrush = AppTheme.Brush(AppTheme.AccentInk);
        _subStatusLabel.Text = "----------------";

        SetOffsetX(0);
        _pickedLabel.Text = $"{_shufflePool[0].LastName}, {_shufflePool[0].FirstName}";
        _slideTargetX = 0;

        _slideTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        _slideTimer.Tick += OnSlideTick;
        _slideTimer.Start();

        _shuffleTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(55)
        };
        _shuffleTimer.Tick += OnShuffleTick;
        _shuffleTimer.Start();
    }

    private void OnSlideTick(object? sender, EventArgs e)
    {
        double diff = _slideTargetX - _slideOffsetX;
        if (Math.Abs(diff) < 0.6)
        {
            SetOffsetX(_slideTargetX);
            return;
        }

        SetOffsetX(_slideOffsetX + diff * 0.42);
    }

    private void OnShuffleTick(object? sender, EventArgs e)
    {
        if (!_isShuffling || _shufflePool.Count == 0 || _targetStudent == null)
        {
            StopShuffleAnimation(resetButtons: true);
            return;
        }

        _shuffleStep++;

        if (_shuffleStep >= _totalShuffleSteps)
        {
            var finalStudent = _targetStudent;
            StopShuffleAnimation(resetButtons: true);
            ApplyFinalPickedStudent(finalStudent);
            return;
        }

        Student previewStudent = (_shuffleStep == _totalShuffleSteps - 1)
            ? _targetStudent
            : _shufflePool[_rng.Next(_shufflePool.Count)];

        SetOffsetX(44);
        _pickedLabel.Text = $"{previewStudent.LastName}, {previewStudent.FirstName}";
        _slideTargetX = 0;

        double progress = (double)_shuffleStep / _totalShuffleSteps;
        int nextIntervalMs = progress switch
        {
            < 0.45 => 55,
            < 0.70 => 85,
            < 0.88 => 125,
            _ => 185
        };

        if (_shuffleTimer != null && (int)_shuffleTimer.Interval.TotalMilliseconds != nextIntervalMs)
        {
            _shuffleTimer.Interval = TimeSpan.FromMilliseconds(nextIntervalMs);
        }
    }

    private void ApplyFinalPickedStudent(Student student)
    {
        _currentlyPickedStudent = student;

        _spotlightBadge.IsVisible = true;
        _spotlightBadge.Background = AppTheme.Brush(AppTheme.AccentSoft);
        _spotlightBadge.BorderBrush = AppTheme.Brush(AppTheme.Accent);
        _spotlightBadgeText.Foreground = AppTheme.Brush(AppTheme.AccentInk);
        _spotlightBadgeText.Text = "Selected for Recitation";
        _pickerCard.BorderBrush = AppTheme.Brush(AppTheme.Accent);

        SetOffsetX(0);
        _pickedLabel.Text = $"{student.LastName}, {student.FirstName}";

        string studentNo = student.StudentNumber?.Trim() ?? string.Empty;
        string courseCode = _viewModel.SelectedCourse?.Code?.Trim() ?? string.Empty;

        if (!string.IsNullOrEmpty(studentNo) && !string.IsNullOrEmpty(courseCode))
            _subStatusLabel.Text = $"Student Number: {studentNo} | {courseCode}";
        else if (!string.IsNullOrEmpty(studentNo))
            _subStatusLabel.Text = $"Student Number: {studentNo}";
        else
            _subStatusLabel.Text = courseCode;

        _confirmBtn.IsEnabled = true;
    }

    private void StopShuffleAnimation(bool resetButtons)
    {
        if (_shuffleTimer != null)
        {
            _shuffleTimer.Stop();
            _shuffleTimer.Tick -= OnShuffleTick;
            _shuffleTimer = null;
        }

        if (_slideTimer != null)
        {
            _slideTimer.Stop();
            _slideTimer.Tick -= OnSlideTick;
            _slideTimer = null;
        }

        _isShuffling = false;
        _shufflePool.Clear();
        _targetStudent = null;
        _slideTargetX = 0;
        SetOffsetX(0);

        if (resetButtons && _pickBtn != null && _pointsInput != null)
        {
            _pickBtn.IsEnabled = true;
            _pointsInput.IsEnabled = true;
        }
    }

    private void SetOffsetX(double x)
    {
        _slideOffsetX = x;
        if (_pickedTextTransform != null)
        {
            _pickedTextTransform.X = x;
        }
    }

    private async System.Threading.Tasks.Task ConfirmAndAwardPointsAsync()
    {
        if (_currentlyPickedStudent == null || _isShuffling || _isAwarding) return;

        _isAwarding = true;
        _confirmBtn.IsEnabled = false;
        _pickBtn.IsEnabled = false;

        var pickedStudent = _currentlyPickedStudent;
        int pointsToAward = (int)(_pointsInput.Value ?? 1);
        string summary = $"Awarded {pointsToAward} pt{(pointsToAward != 1 ? "s" : "")} to {pickedStudent.LastName}, {pickedStudent.FirstName}";
        string keyAtStart = CurrentKey();

        try
        {
            if (_viewModel.SelectedCourse is { } course)
            {
                string date = string.IsNullOrWhiteSpace(_viewModel.SelectedDate)
                    ? DateTime.Today.ToString("yyyy-MM-dd")
                    : _viewModel.SelectedDate.Trim();

                await _viewModel.History.RecordAsync(course.ID, date, "Recitation", summary);
            }

            // The course or date changed while saving; this view already reset for it.
            if (keyAtStart != CurrentKey()) return;

            _awardedIds.Add(pickedStudent.ID);
            _studentPoints[pickedStudent.ID] =
                (_studentPoints.TryGetValue(pickedStudent.ID, out int prev) ? prev : 0) + pointsToAward;

            _recentPicks.RemoveAll(p => p.Student.ID == pickedStudent.ID);
            _recentPicks.Insert(0, new RecentPickEntry(pickedStudent, pointsToAward, DateTime.Now));
            if (_recentPicks.Count > 10) _recentPicks.RemoveAt(10);

            _viewModel.StatusMessage = summary;

            ResetPickerState();
            RefreshRecentPicks();
        }
        catch (Exception ex)
        {
            _viewModel.StatusMessage = $"Couldn't record pick: {ex.Message}";
            if (keyAtStart == CurrentKey()) _confirmBtn.IsEnabled = true;
        }
        finally
        {
            _isAwarding = false;
            if (_pickBtn != null) _pickBtn.IsEnabled = true;
        }
    }

    private void ResetPickerState()
    {
        StopShuffleAnimation(resetButtons: true);
        _currentlyPickedStudent = null;
        _spotlightBadge.IsVisible = false;
        _spotlightBadge.Background = AppTheme.Brush(AppTheme.AccentSoft);
        _spotlightBadge.BorderBrush = AppTheme.Brush(AppTheme.Accent);
        _spotlightBadgeText.Foreground = AppTheme.Brush(AppTheme.AccentInk);
        _spotlightBadgeText.Text = "Selected for Recitation";
        _pickerCard.BorderBrush = AppTheme.Brush("#2F5248");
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
                Foreground = AppTheme.Brush("#8FB3A8"),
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
                Foreground = AppTheme.Brush(AppTheme.Ink)
            });

            logStack.Children.Add(new TextBlock
            {
                Text = entry.PickedAt.ToString("h:mm tt"),
                FontSize = 11.5,
                Foreground = AppTheme.Brush("#8FB3A8")
            });

            Grid.SetColumn(logStack, 0);
            rowGrid.Children.Add(logStack);

            int totalPoints = _studentPoints.TryGetValue(entry.Student.ID, out int pts) ? pts : entry.Points;
            var pointsBadge = new Border
            {
                Background = AppTheme.Brush(AppTheme.Success),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 4),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = $"{totalPoints} pt{(totalPoints != 1 ? "s" : "")}",
                    FontSize = 12,
                    FontWeight = FontWeight.Bold,
                    Foreground = AppTheme.Brush(AppTheme.Ink)
                }
            };
            Grid.SetColumn(pointsBadge, 1);
            rowGrid.Children.Add(pointsBadge);

            _recentPicksPanel.Children.Add(rowGrid);
        }
    }
}
