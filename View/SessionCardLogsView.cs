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

        AttachedToVisualTree += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.ActivityLogs.CollectionChanged -= OnActivityLogsCollectionChanged;

            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            _viewModel.ActivityLogs.CollectionChanged += OnActivityLogsCollectionChanged;

            RefreshLogs();
        };

        DetachedFromVisualTree += (_, _) =>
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
            Foreground = AppTheme.Brush(AppTheme.Ink),
            VerticalAlignment = VerticalAlignment.Center
        });

        var clearBtn = AppTheme.Btn("Clear History", "danger-ghost", new Thickness(12, 7));
        clearBtn.FontSize = 12;
        ToolTip.SetTip(clearBtn, "Clears the activity history of every date in this course");
        clearBtn.Click += async (_, _) =>
        {
            var owner = TopLevel.GetTopLevel(this) as Window;
            if (owner is null) return;

            var confirm = new ConfirmDialog(
                "Clear Activity History",
                "This clears the activity history of every date in this course, not only the date shown here. This cannot be undone.",
                "Clear History",
                isDestructive: true);
            if (!await confirm.ShowDialogAsync(owner))
                return;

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
            Foreground = AppTheme.Brush("#8FB3A8"),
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

        string selectedDate = _viewModel.SelectedDate?.Trim() ?? string.Empty;
        var logs = _viewModel.ActivityLogs?
            .Where(l => selectedDate.Length == 0 || l.Date == selectedDate)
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
        // The view model reports the real outcome (cleared / already empty / error).
        await _viewModel.ClearActivityLogsAsync();
    }

    private static Control BuildLogCard(ActivityLog log)
    {
        string typeTag = (log.ActivityType ?? "ACTIVITY").ToUpperInvariant();
        string description = GetLogDescription(log);
        string timestamp = GetLogTimestamp(log);

        var cardBorder = new Border
        {
            Background = AppTheme.Brush("#0D1915"),
            BorderBrush = AppTheme.Brush("#1F3830"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 12)
        };

        var rowGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto")
        };

        // A Grid (not a horizontal StackPanel) so long descriptions wrap instead of being clipped.
        var leftStack = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto, *"),
            ColumnSpacing = 6,
            Margin = new Thickness(0, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center
        };

        var tagBlock = new TextBlock
        {
            Text = $"[{typeTag}]",
            Foreground = AppTheme.Brush(AppTheme.AccentInk),
            FontWeight = FontWeight.Bold,
            FontSize = 12.5,
            VerticalAlignment = VerticalAlignment.Top
        };
        Grid.SetColumn(tagBlock, 0);
        leftStack.Children.Add(tagBlock);

        var descriptionBlock = new TextBlock
        {
            Text = description,
            Foreground = AppTheme.Brush(AppTheme.Ink),
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Top,
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetColumn(descriptionBlock, 1);
        leftStack.Children.Add(descriptionBlock);

        Grid.SetColumn(leftStack, 0);
        rowGrid.Children.Add(leftStack);

        var timeBlock = new TextBlock
        {
            Text = timestamp,
            Foreground = AppTheme.Brush("#8FB3A8"),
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
