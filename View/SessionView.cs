using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

public class SessionView : UserControl
{
    private readonly CourseViewModel _viewModel;

    private Control _emptyStateView = null!;
    private Control _sessionHistoryView = null!;
    private SessionCardView _sessionCardView = null!;

    private TextBlock _historyCourseHeaderText = null!;
    private TextBlock _historyStatsText = null!;
    private WrapPanel _sessionListPanel = null!;
    
    private bool _isRefreshing = false;
    private List<Session> _localDraftSessions = new();

    public SessionView(CourseViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = _viewModel;

        _emptyStateView = BuildEmptyState();
        _sessionCardView = new SessionCardView(
            _viewModel, 
            onBackToHistory: () => 
            {
                Content = _sessionHistoryView;
                _isRefreshing = false;
                RefreshSessionHistory();
            }, 
            onSaveAndClose: async () => 
            {
                await _viewModel.WaitForPendingLoadsAsync();
                _localDraftSessions.Clear();
                
                await _viewModel.LoadSessionsAsync();
                await _viewModel.WaitForPendingLoadsAsync();
                
                Content = _sessionHistoryView;
                _isRefreshing = false;
                RefreshSessionHistory();
            }
        );
        
        _sessionHistoryView = BuildSessionHistoryView();

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.Sessions.CollectionChanged += OnSessionsCollectionChanged; 

        UpdateActiveView();

        this.DetachedFromVisualTree += (_, _) =>
        {
            _viewModel.Sessions.CollectionChanged -= OnSessionsCollectionChanged;
        };
    }

    private void OnSessionsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (Content != _sessionHistoryView) return;
        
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
            UpdateActiveView();
        }
    }

    private void UpdateActiveView()
    {
        try 
        {
            Course? selectedCourse = _viewModel.SelectedCourse;
            if (selectedCourse is null)
            {
                Content = _emptyStateView;
                return;
            }

            _historyCourseHeaderText.Text = $"{selectedCourse.Code} | {selectedCourse.Name}";
            Content = _sessionHistoryView;
            _isRefreshing = false;
            RefreshSessionHistory();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"CRASH: {ex.Message}");
        }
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

    private Control BuildSessionHistoryView()
    {
        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, Auto, *"),
            Background = new SolidColorBrush(Color.Parse("#1E1E1E"))
        };

        var topBar = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto, *, Auto"),
            Margin = new Thickness(24, 20)
        };
        
        var backBtn = new Button 
        { 
            Content = "< Back", 
            Background = Brushes.Transparent, 
            Foreground = Brushes.White, 
            FontSize = 14
        };
        backBtn.Click += (_, _) => 
        {
            _viewModel.SelectedCourse = null; 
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
        
        newSessionBtn.Click += async (_, _) => 
        {
            var parentWindow = TopLevel.GetTopLevel(this) as Window;
            if (parentWindow is null) return;

            var dialog = new CreateSessionDialog();
            string? chosenDate = await dialog.ShowDialogAsync(parentWindow);
            
            if (chosenDate is not null)
            {
                bool exists = _viewModel.Sessions.Any(s => s.Date == chosenDate) || 
                              _localDraftSessions.Any(s => s.Date == chosenDate);
                
                if (!exists)
                {
                    int currentCourseId = _viewModel.SelectedCourse?.ID ?? 0;
                    var draftSession = new Session(0, chosenDate, currentCourseId);
                    _localDraftSessions.Add(draftSession);
                }

                _isRefreshing = false;
                RefreshSessionHistory();
            }
        };

        Grid.SetColumn(newSessionBtn, 2);
        topBar.Children.Add(newSessionBtn);
        
        Grid.SetRow(topBar, 0);
        rootGrid.Children.Add(topBar);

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

    private Control BuildSessionCard(Session session, int presentCount, int absentCount, int groupCount, int pickCount)
    {
        var cardBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#2D2D30")),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Width = 350,
            Margin = new Thickness(0, 0, 16, 16)
        };

        var stack = new StackPanel { Spacing = 12 };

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
            FontSize = 16,
            Padding = new Thickness(8)
        };
        
        deleteBtn.Click += async (_, e) => 
        { 
            e.Handled = true;
            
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
                System.Diagnostics.Debug.WriteLine($"Delete Error: {ex.Message}");
            }

            if (Content == _sessionHistoryView)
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
            Text = $"{presentCount} Present | {absentCount} Absent", 
            Foreground = Brushes.LightGray,
            FontSize = 13
        };
        stack.Children.Add(statsText);

        stack.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(Color.Parse("#3A3A3D")), Margin = new Thickness(0, 4) });

        var footerText = new TextBlock 
        { 
            Text = $"Groups: {groupCount} | Picks: {pickCount}", 
            Foreground = Brushes.Gray, 
            FontSize = 12 
        };
        stack.Children.Add(footerText);

        cardBorder.Child = stack;

        // Use PointerPressed instead of a wrapper button to prevent event bubbling conflicts
        cardBorder.PointerPressed += async (_, e) =>
        {
            if (e.Source is Button) return;

            _viewModel.SelectedDate = session.Date;
            await _viewModel.WaitForPendingLoadsAsync();
            Content = _sessionCardView;
            _sessionCardView.ForceUpdateDate();
        };

        return cardBorder;
    }

    private void RefreshSessionHistory()
    {
        if (Content != _sessionHistoryView) return;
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
            
            if (_historyStatsText != null)
                _historyStatsText.Text = $"{allSessions.Count} sessions";

            foreach (var session in allSessions)
            {
                int presentCount = 0;
                int absentCount = 0;
                int groupCount = 0;
                int pickCount = 0;

                if (session.Date == _viewModel.SelectedDate)
                {
                    presentCount = _viewModel.AttendanceList.Count(a => a.IsPresent);
                    absentCount = _viewModel.AttendanceList.Count(a => !a.IsPresent);
                    groupCount = _viewModel.Groups.Count;
                    pickCount = _viewModel.ActivityLogs?
                        .Count(log => log.Date == session.Date && log.ActivityType == "Recitation") ?? 0;
                }

                _sessionListPanel.Children.Add(BuildSessionCard(session, presentCount, absentCount, groupCount, pickCount));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Refresh Error: {ex.Message}");
        }
        finally
        {
            _isRefreshing = false;
        }
    }
}