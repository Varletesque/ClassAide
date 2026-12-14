using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

namespace ClassAideApp.View;

public class SessionView : UserControl
{
    private readonly CourseViewModel _viewModel;
    private readonly StatusBanner _statusBanner;
    private CancellationTokenSource? _statusCts;

    private ContentControl _workspaceHost = null!;
    private Control _emptyStateView = null!;
    private Control _sessionHistoryView = null!;
    private SessionCardView _sessionCardView = null!;

    private TextBlock _historyCourseHeaderText = null!;
    private TextBlock _historyStatsText = null!;
    private WrapPanel _sessionListPanel = null!;

    private bool _isRefreshing;
    private readonly List<Session> _localDraftSessions = new();

    public SessionView(CourseViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = _viewModel;

        _statusBanner = new StatusBanner();
        _emptyStateView = BuildEmptyState();
        _sessionCardView = new SessionCardView(
            _viewModel,
            onBackToHistory: () =>
            {
                _workspaceHost.Content = _sessionHistoryView;
                _isRefreshing = false;
                RefreshSessionHistory();
            },
            onSaveAndClose: async () =>
            {
                await _viewModel.WaitForPendingLoadsAsync();
                _localDraftSessions.Clear();

                await _viewModel.LoadSessionsAsync();
                await _viewModel.WaitForPendingLoadsAsync();

                _workspaceHost.Content = _sessionHistoryView;
                _isRefreshing = false;
                RefreshSessionHistory();
            });

        _sessionHistoryView = BuildSessionHistoryView();
        Content = BuildRootShell();

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.Sessions.CollectionChanged += OnSessionsCollectionChanged;

        BindStatusMessage(_viewModel);
        UpdateActiveView();

        this.DetachedFromVisualTree += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.Sessions.CollectionChanged -= OnSessionsCollectionChanged;
            _statusCts?.Cancel();
            _statusCts?.Dispose();
        };
    }

    private Control BuildRootShell()
    {
        var shellGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("*, Auto"),
            Background = new SolidColorBrush(Color.Parse("#18181B"))
        };

        _workspaceHost = new ContentControl
        {
            Content = _emptyStateView
        };
        Grid.SetRow(_workspaceHost, 0);
        shellGrid.Children.Add(_workspaceHost);

        var statusBar = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#111113")),
            BorderBrush = new SolidColorBrush(Color.Parse("#27272A")),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(28, 8),
            Child = _statusBanner
        };
        Grid.SetRow(statusBar, 1);
        shellGrid.Children.Add(statusBar);

        return shellGrid;
    }

    private void BindStatusMessage(CourseViewModel viewModel)
    {
        ApplyStatus(viewModel.StatusMessage);

        AddHandler(InputElement.PointerPressedEvent, (_, _) => ResetStatusToReady(), handledEventsToo: true);

        if (viewModel is INotifyPropertyChanged npc)
        {
            npc.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(viewModel.StatusMessage))
                {
                    Dispatcher.UIThread.Post(() => ApplyStatus(viewModel.StatusMessage));
                }
            };
        }
    }

    private async void ApplyStatus(string? message)
    {
        _statusCts?.Cancel();
        _statusCts?.Dispose();
        _statusCts = null;

        if (string.IsNullOrWhiteSpace(message))
        {
            ResetStatusToReady();
            return;
        }

        _statusBanner.Opacity = 1.0;
        _statusBanner.SetStatus(message);

        var cts = new CancellationTokenSource();
        _statusCts = cts;

        try
        {
            await Task.Delay(TimeSpan.FromSeconds(3), cts.Token);
            if (!cts.IsCancellationRequested)
            {
                ResetStatusToReady();
            }
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer status update or user interaction
        }
    }

    private void ResetStatusToReady()
    {
        _statusCts?.Cancel();
        _statusCts?.Dispose();
        _statusCts = null;
        _statusBanner.Opacity = 0.85;
        _statusBanner.SetStatus("Workspace ready", StatusTone.Neutral);
    }

    private void OnSessionsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_workspaceHost.Content != _sessionHistoryView) return;

        Dispatcher.UIThread.Post(() =>
        {
            _isRefreshing = false;
            RefreshSessionHistory();
        });
    }

    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CourseViewModel.SelectedCourse))
        {
            _localDraftSessions.Clear();
            await _viewModel.WaitForPendingLoadsAsync();
            Dispatcher.UIThread.Post(UpdateActiveView);
        }
        else if (e.PropertyName == nameof(CourseViewModel.AttendanceList)
                 || e.PropertyName == nameof(CourseViewModel.Groups)
                 || e.PropertyName == nameof(CourseViewModel.ActivityLogs))
        {
            Dispatcher.UIThread.Post(() =>
            {
                _isRefreshing = false;
                RefreshSessionHistory();
            });
        }
    }

    private void UpdateActiveView()
    {
        try
        {
            Course? selectedCourse = _viewModel.SelectedCourse;
            if (selectedCourse is null)
            {
                _workspaceHost.Content = _emptyStateView;
                return;
            }

            _historyCourseHeaderText.Text = $"{selectedCourse.Code} | {selectedCourse.Name}";
            _workspaceHost.Content = _sessionHistoryView;
            _isRefreshing = false;
            RefreshSessionHistory();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"SessionView update error: {ex}");
        }
    }

    private Control BuildEmptyState()
    {
        return new Border
        {
            Background = new SolidColorBrush(Color.Parse("#18181B")),
            Child = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = 8,
                Children =
                {
                    new TextBlock
                    {
                        Text = "Select a class from the left",
                        Foreground = Brushes.White,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        FontSize = 20,
                        FontWeight = FontWeight.Bold
                    },
                    new TextBlock
                    {
                        Text = "Choose a course to start tracking attendance, groups, and recitations",
                        Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        FontSize = 13.5
                    }
                }
            }
        };
    }

    private Control BuildSessionHistoryView()
    {
        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, Auto, *"),
            Background = new SolidColorBrush(Color.Parse("#18181B"))
        };

        var topBar = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto, *, Auto"),
            Margin = new Thickness(28, 22, 28, 12)
        };

        var backBtn = new Button
        {
            Content = "< Back",
            Background = Brushes.Transparent,
            Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
            FontSize = 13.5,
            VerticalAlignment = VerticalAlignment.Center
        };
        backBtn.Click += (_, _) => _viewModel.SelectedCourse = null;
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
            Padding = new Thickness(16, 9),
            FontSize = 12
        };

        newSessionBtn.Click += async (_, _) =>
        {
            var parentWindow = TopLevel.GetTopLevel(this) as Window;
            if (parentWindow is null) return;

            var dialog = new CreateSessionDialog();
            string? chosenDate = await dialog.ShowDialogAsync(parentWindow);

            if (!string.IsNullOrWhiteSpace(chosenDate))
            {
                bool exists = _viewModel.Sessions.Any(s => s.Date == chosenDate)
                              || _localDraftSessions.Any(s => s.Date == chosenDate);

                if (!exists)
                {
                    int currentCourseId = _viewModel.SelectedCourse?.ID ?? 0;
                    _localDraftSessions.Add(new Session(0, chosenDate, currentCourseId));
                }

                _isRefreshing = false;
                RefreshSessionHistory();
            }
        };

        Grid.SetColumn(newSessionBtn, 2);
        topBar.Children.Add(newSessionBtn);
        Grid.SetRow(topBar, 0);
        rootGrid.Children.Add(topBar);

        var headerGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto"),
            Margin = new Thickness(28, 8, 28, 16)
        };
        headerGrid.Children.Add(new TextBlock
        {
            Text = "Session history",
            FontSize = 16,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White
        });

        _historyStatsText = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
            FontSize = 12.5
        };
        Grid.SetColumn(_historyStatsText, 1);
        headerGrid.Children.Add(_historyStatsText);
        Grid.SetRow(headerGrid, 1);
        rootGrid.Children.Add(headerGrid);

        _sessionListPanel = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(28, 0, 28, 24)
        };

        var scrollViewer = new ScrollViewer
        {
            Content = _sessionListPanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        Grid.SetRow(scrollViewer, 2);
        rootGrid.Children.Add(scrollViewer);

        return rootGrid;
    }

    private Control BuildSessionCard(Session session, int presentCount, int absentCount, int groupCount, int pickCount)
    {
        var cardBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#26262B")),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(18, 16),
            Width = 370,
            Margin = new Thickness(0, 0, 16, 16),
            Cursor = new Cursor(StandardCursorType.Hand)
        };

        var stack = new StackPanel { Spacing = 10 };

        var headerRow = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto, *, Auto") };

        DateTime parsedDate = DateTime.TryParse(session.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)
            ? dt
            : DateTime.Today;

        var dateText = new TextBlock
        {
            Text = parsedDate.ToString("MMM dd, yyyy", CultureInfo.InvariantCulture),
            FontWeight = FontWeight.Bold,
            FontSize = 15,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(dateText, 0);
        headerRow.Children.Add(dateText);

        var todayBadge = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 3),
            Margin = new Thickness(10, 0, 0, 0),
            IsVisible = parsedDate.Date == DateTime.Today,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = "Today",
                Foreground = Brushes.White,
                FontSize = 11,
                FontWeight = FontWeight.Bold
            }
        };
        Grid.SetColumn(todayBadge, 1);
        headerRow.Children.Add(todayBadge);

        var deleteBtn = new Button
        {
            Content = "🗑",
            Background = Brushes.Transparent,
            Foreground = new SolidColorBrush(Color.Parse("#FF5252")),
            FontSize = 14,
            Padding = new Thickness(6, 2)
        };

        deleteBtn.Click += async (_, e) =>
        {
            e.Handled = true;

            var owner = TopLevel.GetTopLevel(this) as Window;
            if (owner != null)
            {
                var confirm = new ConfirmDialog(
                    "Delete Session",
                    $"Delete session on {parsedDate.ToString("MMM dd, yyyy", CultureInfo.InvariantCulture)}?",
                    "Delete Session",
                    isDestructive: true);
                if (!await confirm.ShowDialogAsync(owner))
                    return;
            }

            if (session.ID == 0)
            {
                _localDraftSessions.RemoveAll(s => s.Date == session.Date && s.ID == 0);
                _isRefreshing = false;
                RefreshSessionHistory();
                return;
            }

            try
            {
                _viewModel.SelectedDate = session.Date;
                await _viewModel.WaitForPendingLoadsAsync();
                await _viewModel.DeleteAttendanceSessionAsync();
                await _viewModel.WaitForPendingLoadsAsync();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Delete session error: {ex}");
            }

            if (_workspaceHost.Content == _sessionHistoryView)
            {
                _isRefreshing = false;
                RefreshSessionHistory();
            }
        };

        Grid.SetColumn(deleteBtn, 2);
        headerRow.Children.Add(deleteBtn);
        stack.Children.Add(headerRow);

        var statsText = new TextBlock
        {
            Text = $"{presentCount} Present  |  {absentCount} Absent",
            Foreground = new SolidColorBrush(Color.Parse("#D1D5DB")),
            FontSize = 12.5
        };
        stack.Children.Add(statsText);

        var divider = new Border
        {
            Height = 1,
            Background = new SolidColorBrush(Color.Parse("#323238")),
            Margin = new Thickness(0, 2)
        };
        stack.Children.Add(divider);

        var footerText = new TextBlock
        {
            Text = $"Groups: {groupCount}  |  Picks: {pickCount}",
            Foreground = new SolidColorBrush(Color.Parse("#9CA3AF")),
            FontSize = 12
        };
        stack.Children.Add(footerText);

        cardBorder.Child = stack;

        cardBorder.PointerPressed += async (_, e) =>
        {
            if (e.Source is Button) return;

            _viewModel.SelectedDate = session.Date;
            await _viewModel.WaitForPendingLoadsAsync();
            _workspaceHost.Content = _sessionCardView;
            _sessionCardView.ForceUpdateDate();
        };

        return cardBorder;
    }

    private void RefreshSessionHistory()
    {
        if (_workspaceHost.Content != _sessionHistoryView) return;
        if (_isRefreshing) return;
        _isRefreshing = true;

        try
        {
            if (_sessionListPanel == null) return;

            _sessionListPanel.Children.Clear();

            var allSessions = new List<Session>(_viewModel.Sessions);

            foreach (var draft in _localDraftSessions)
            {
                if (!allSessions.Any(s => s.Date == draft.Date))
                {
                    allSessions.Add(draft);
                }
            }

            allSessions = allSessions.OrderByDescending(s => s.Date).ToList();

            int studentCount = _viewModel.Students?.Count ?? _viewModel.AttendanceList?.Count ?? 0;
            if (_historyStatsText != null)
                _historyStatsText.Text = $"{allSessions.Count} sessions · {studentCount} students";

            foreach (var session in allSessions)
            {
                int presentCount = 0;
                int absentCount = 0;
                int groupCount = _viewModel.Groups?.Count ?? 0;
                int pickCount = _viewModel.ActivityLogs?
                    .Count(log => log.Date == session.Date && log.ActivityType == "Recitation") ?? 0;

                if (session.Date == _viewModel.SelectedDate && _viewModel.AttendanceList != null)
                {
                    presentCount = _viewModel.AttendanceList.Count(a => a.IsPresent);
                    absentCount = _viewModel.AttendanceList.Count(a => !a.IsPresent);
                }

                _sessionListPanel.Children.Add(BuildSessionCard(session, presentCount, absentCount, groupCount, pickCount));
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Refresh session history error: {ex}");
        }
        finally
        {
            _isRefreshing = false;
        }
    }
}