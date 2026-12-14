using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

namespace ClassAideApp.View;

public class SessionLogsView : UserControl
{
    private readonly ClassViewModel _viewModel;
    private StackPanel _logsListPanel = null!;
    private TextBlock _emptyLogsText = null!;

    public SessionLogsView(ClassViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        DataContext = _viewModel;

        Content = BuildLayout();

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.ActivityLogs.CollectionChanged += OnActivityLogsCollectionChanged;

        this.DetachedFromVisualTree += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.ActivityLogs.CollectionChanged -= OnActivityLogsCollectionChanged;
        };

        RefreshLogs();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ClassViewModel.SelectedDate)
            or nameof(ClassViewModel.SelectedCourse)
            or nameof(ClassViewModel.ActivityLogs))
        {
            Dispatcher.UIThread.Post(RefreshLogs);
        }
    }

    private void OnActivityLogsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => Dispatcher.UIThread.Post(RefreshLogs);

    private Control BuildLayout()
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

        var clearBtn = new Button
        {
            Content = "Clear History",
            Background = new SolidColorBrush(Color.Parse("#323237")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.SemiBold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 7),
            FontSize = 12
        };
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

            await ClearHistoryAsync();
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

    public void RefreshLogs()
    {
        if (_logsListPanel == null) return;

        _logsListPanel.Children.Clear();

        var logs = _viewModel.ActivityLogs?
            .Where(l => string.IsNullOrWhiteSpace(_viewModel.SelectedDate) || l.Date == _viewModel.SelectedDate)
            .ToList() ?? new List<ActivityLog>();

        if (_emptyLogsText != null)
        {
            _emptyLogsText.IsVisible = logs.Count == 0;
        }

        foreach (var log in logs)
        {
            _logsListPanel.Children.Add(BuildLogCard(log));
        }
    }

    private async Task ClearHistoryAsync()
    {
        await _viewModel.ClearActivityLogsAsync();
        _viewModel.StatusMessage = "Activity history cleared";
        RefreshLogs();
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
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap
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
}