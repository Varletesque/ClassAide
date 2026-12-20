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
    private readonly ClassViewModel _viewModel;
    private readonly StatusBanner _statusBanner;
    private CancellationTokenSource? _statusCts;

    private ContentControl _workspaceHost = null!;
    private Control _emptyStateView = null!;
    private Control _sessionHistoryView = null!;
    private SessionCardView _sessionCardView = null!;

    private TextBlock _historyCourseCodeText = null!;
    private TextBlock _historyCourseNameText = null!;
    private TextBlock _historyStatsText = null!;
    private TextBlock _emptySessionsText = null!;
    private WrapPanel _sessionListPanel = null!;

    private bool _isRefreshing;
    private readonly List<Session> _localDraftSessions = new();

    public SessionView(ClassViewModel viewModel)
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
                try
                {
                    await _viewModel.WaitForPendingLoadsAsync();

                    await _viewModel.LoadSessionsAsync();
                    await _viewModel.WaitForPendingLoadsAsync();

                    // Keep other unsaved draft dates; drop only the ones that are now saved.
                    _localDraftSessions.RemoveAll(d => _viewModel.Sessions.Any(s => s.Date == d.Date));
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"Save and close error: {ex}");
                }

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
            _viewModel.PropertyChanged -= OnStatusPropertyChanged;
            _viewModel.Sessions.CollectionChanged -= OnSessionsCollectionChanged;
            RemoveHandler(InputElement.PointerPressedEvent, OnAnyPointerPressed);
            _statusCts?.Cancel();
            _statusCts?.Dispose();
        };
    }

    private Control BuildRootShell()
    {
        var shellGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("*, Auto"),
            Background = AppTheme.Brush("#08110E")
        };

        _workspaceHost = new ContentControl
        {
            Content = _emptyStateView
        };
        Grid.SetRow(_workspaceHost, 0);
        shellGrid.Children.Add(_workspaceHost);

        var statusBar = new Border
        {
            Background = AppTheme.Brush("#050C09"),
            BorderBrush = AppTheme.Brush("#14251F"),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(28, 8),
            Child = _statusBanner
        };
        Grid.SetRow(statusBar, 1);
        shellGrid.Children.Add(statusBar);

        return shellGrid;
    }

    private void BindStatusMessage(ClassViewModel viewModel)
    {
        ApplyStatus(viewModel.StatusMessage);

        AddHandler(InputElement.PointerPressedEvent, OnAnyPointerPressed, handledEventsToo: true);
        viewModel.PropertyChanged += OnStatusPropertyChanged;
    }

    private void OnAnyPointerPressed(object? sender, PointerPressedEventArgs e) => ResetStatusToReady();

    private void OnStatusPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ClassViewModel.StatusMessage))
            Dispatcher.UIThread.Post(() => ApplyStatus(_viewModel.StatusMessage));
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
        if (e.PropertyName == nameof(ClassViewModel.SelectedCourse))
        {
            _localDraftSessions.Clear();
            try
            {
                await _viewModel.WaitForPendingLoadsAsync();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Pending load failed: {ex}");
            }

            Dispatcher.UIThread.Post(UpdateActiveView);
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

            _historyCourseCodeText.Text = selectedCourse.Code;
            _historyCourseNameText.Text = selectedCourse.Name;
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
            Background = AppTheme.Brush("#08110E"),
            Child = new Border
            {
                Background = AppTheme.Brush("#0D1915"),
                BorderBrush = AppTheme.Brush("#1F3830"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(36, 28),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = "Select a class from the left",
                            Foreground = AppTheme.Brush(AppTheme.Ink),
                            HorizontalAlignment = HorizontalAlignment.Center,
                            FontSize = 20,
                            FontWeight = FontWeight.Bold
                        },
                        new TextBlock
                        {
                            Text = "Choose a course to manage sessions, attendance, groups, and recitations",
                            Foreground = AppTheme.Brush("#8FB3A8"),
                            HorizontalAlignment = HorizontalAlignment.Center,
                            FontSize = 13.5
                        }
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
            Background = AppTheme.Brush("#08110E")
        };

        var topBarBorder = new Border
        {
            Background = AppTheme.Brush("#0D1915"),
            BorderBrush = AppTheme.Brush("#1F3830"),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(28, 16)
        };

        var topBar = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto, *, Auto")
        };

        var backBtn = AppTheme.Btn("\u2039  Back", "ghost", new Thickness(10, 6));
        backBtn.FontSize = 13.5;
        backBtn.VerticalAlignment = VerticalAlignment.Center;
        backBtn.Click += (_, _) => _viewModel.SelectedCourse = null;
        Grid.SetColumn(backBtn, 0);
        topBar.Children.Add(backBtn);

        _historyCourseCodeText = new TextBlock
        {
            FontSize = 13,
            FontWeight = FontWeight.Bold,
            LetterSpacing = 0.5,
            Foreground = AppTheme.Brush("#8FB3A8"),
            HorizontalAlignment = HorizontalAlignment.Center
        };

        _historyCourseNameText = new TextBlock
        {
            FontSize = 19,
            FontWeight = FontWeight.Bold,
            Foreground = AppTheme.Brush(AppTheme.Ink),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        };

        var headerTitleStack = new StackPanel
        {
            Spacing = 2,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        headerTitleStack.Children.Add(_historyCourseCodeText);
        headerTitleStack.Children.Add(_historyCourseNameText);

        Grid.SetColumn(headerTitleStack, 1);
        topBar.Children.Add(headerTitleStack);

        var newSessionBtn = AppTheme.Btn("+ NEW SESSION", "primary", new Thickness(16, 9));
        newSessionBtn.FontSize = 12;
        newSessionBtn.VerticalAlignment = VerticalAlignment.Center;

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
        topBarBorder.Child = topBar;
        Grid.SetRow(topBarBorder, 0);
        rootGrid.Children.Add(topBarBorder);

        var headerGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto"),
            Margin = new Thickness(28, 18, 28, 16)
        };
        headerGrid.Children.Add(new TextBlock
        {
            Text = "Session history",
            FontSize = 16,
            FontWeight = FontWeight.Bold,
            Foreground = AppTheme.Brush(AppTheme.Ink)
        });

        _historyStatsText = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = AppTheme.Brush("#8FB3A8"),
            FontSize = 12.5
        };
        Grid.SetColumn(_historyStatsText, 1);
        headerGrid.Children.Add(_historyStatsText);
        Grid.SetRow(headerGrid, 1);
        rootGrid.Children.Add(headerGrid);

        var listContainer = new Grid
        {
            Margin = new Thickness(28, 0, 28, 24)
        };

        _emptySessionsText = new TextBlock
        {
            Text = "No sessions yet. Click + NEW SESSION to start a date-stamped record.",
            Foreground = AppTheme.Brush("#8FB3A8"),
            FontSize = 13.5,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false
        };
        listContainer.Children.Add(_emptySessionsText);

        _sessionListPanel = new WrapPanel
        {
            Orientation = Orientation.Horizontal
        };

        var scrollViewer = new ScrollViewer
        {
            Content = _sessionListPanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        listContainer.Children.Add(scrollViewer);

        Grid.SetRow(listContainer, 2);
        rootGrid.Children.Add(listContainer);

        return rootGrid;
    }

    private Control BuildSessionCard(Session session, int? presentCount, int? absentCount, int pickCount)
    {
        var normalBg = AppTheme.Brush("#11201B");
        var hoverBg = AppTheme.Brush("#173028");

        var cardBorder = new Border
        {
            Background = normalBg,
            BorderBrush = AppTheme.Brush("#24413A"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(18, 16),
            Width = 370,
            Margin = new Thickness(0, 0, 16, 16),
            Cursor = new Cursor(StandardCursorType.Hand)
        };

        cardBorder.PointerEntered += (_, _) => cardBorder.Background = hoverBg;
        cardBorder.PointerExited += (_, _) => cardBorder.Background = normalBg;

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
            Foreground = AppTheme.Brush(AppTheme.Ink),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(dateText, 0);
        headerRow.Children.Add(dateText);

        var todayBadge = new Border
        {
            Background = AppTheme.Brush(AppTheme.AccentSoft),
            BorderBrush = AppTheme.Brush(AppTheme.Accent),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 2),
            Margin = new Thickness(10, 0, 0, 0),
            IsVisible = parsedDate.Date == DateTime.Today,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = "Today",
                Foreground = AppTheme.Brush(AppTheme.AccentInk),
                FontSize = 11,
                FontWeight = FontWeight.Bold
            }
        };
        Grid.SetColumn(todayBadge, 1);
        headerRow.Children.Add(todayBadge);

        var deleteBtn = AppTheme.Btn("\u2715", "danger-ghost", new Thickness(0));
        deleteBtn.Width = 28;
        deleteBtn.Height = 28;
        deleteBtn.FontSize = 12;
        ToolTip.SetTip(deleteBtn, "Delete session");

        deleteBtn.Click += async (_, e) =>
        {
            e.Handled = true;

            var owner = TopLevel.GetTopLevel(this) as Window;
            if (owner is null) return;

            var confirm = new ConfirmDialog(
                "Delete Session",
                $"Delete session on {parsedDate.ToString("MMM dd, yyyy", CultureInfo.InvariantCulture)}?",
                "Delete Session",
                isDestructive: true);
            if (!await confirm.ShowDialogAsync(owner))
                return;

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

        string statsLabel = session.ID == 0
            ? "Not saved yet"
            : presentCount is { } present && absentCount is { } absent
                ? $"{present} Present  |  {absent} Absent"
                : "Open to see attendance";

        stack.Children.Add(new TextBlock
        {
            Text = statsLabel,
            Foreground = AppTheme.Brush(AppTheme.InkSoft),
            FontSize = 12.5
        });

        stack.Children.Add(new Border
        {
            Height = 1,
            Background = AppTheme.Brush("#24413A"),
            Margin = new Thickness(0, 2)
        });

        // Groups belong to the course, not to a single session, so they are not counted per card.
        stack.Children.Add(new TextBlock
        {
            Text = $"Recitation picks: {pickCount}",
            Foreground = AppTheme.Brush(AppTheme.Muted),
            FontSize = 12
        });

        cardBorder.Child = stack;

        cardBorder.PointerPressed += async (_, e) =>
        {
            if (e.Source is Button) return;

            try
            {
                _viewModel.SelectedDate = session.Date;
                await _viewModel.WaitForPendingLoadsAsync();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Open session error: {ex}");
            }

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

            if (_emptySessionsText != null)
            {
                _emptySessionsText.IsVisible = allSessions.Count == 0;
            }

            int studentCount = _viewModel.Students?.Count ?? _viewModel.AttendanceList?.Count ?? 0;
            if (_historyStatsText != null)
                _historyStatsText.Text = $"{allSessions.Count} sessions · {studentCount} students";

            foreach (var session in allSessions)
            {
                int pickCount = _viewModel.ActivityLogs?
                    .Count(log => log.Date == session.Date && log.ActivityType == "Recitation") ?? 0;

                // Only the open date has its attendance loaded.
                int? presentCount = null;
                int? absentCount = null;
                if (session.Date == _viewModel.SelectedDate && _viewModel.AttendanceList != null)
                {
                    presentCount = _viewModel.AttendanceList.Count(a => a.IsPresent);
                    absentCount = _viewModel.AttendanceList.Count(a => !a.IsPresent);
                }

                _sessionListPanel.Children.Add(BuildSessionCard(session, presentCount, absentCount, pickCount));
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
