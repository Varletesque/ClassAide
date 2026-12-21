using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

namespace ClassAideApp.View;

public class GroupMakerView : UserControl
{
    private readonly ClassViewModel _viewModel;
    private WrapPanel _groupsPanel = null!;

    public GroupMakerView(ClassViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = _viewModel;

        Content = BuildLayout();

        AttachedToVisualTree += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.Groups.CollectionChanged -= OnGroupsCollectionChanged;

            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            _viewModel.Groups.CollectionChanged += OnGroupsCollectionChanged;

            RefreshGroups();
        };

        DetachedFromVisualTree += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.Groups.CollectionChanged -= OnGroupsCollectionChanged;
        };
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ClassViewModel.Groups))
        {
            RefreshGroups();
        }
    }

    private void OnGroupsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RefreshGroups();
    }

    private Control BuildLayout()
    {
        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, *"),
            Margin = new Thickness(28, 18)
        };

        var topBar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Margin = new Thickness(0, 0, 0, 16)
        };

        var sizeLabel = new TextBlock
        {
            Text = "Group size",
            Foreground = AppTheme.Brush(AppTheme.InkSoft),
            VerticalAlignment = VerticalAlignment.Center,
            FontWeight = FontWeight.SemiBold,
            FontSize = 13
        };

        // Stepper:  [ - | 4 | + ]  (whole numbers only, 1 to 50)
        const int MinSize = 1, MaxSize = 50;
        int groupSize = Math.Clamp(_viewModel.GroupSize, MinSize, MaxSize);

        var sizeValue = new TextBlock
        {
            Text = groupSize.ToString(),
            MinWidth = 48,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 15,
            FontWeight = FontWeight.Bold,
            Foreground = AppTheme.Brush(AppTheme.Ink)
        };

        void SetSize(int value)
        {
            groupSize = Math.Clamp(value, MinSize, MaxSize);
            sizeValue.Text = groupSize.ToString();
            _viewModel.GroupSize = groupSize;
        }

        Button StepButton(string glyph, int delta)
        {
            var btn = AppTheme.Btn(glyph, "stepper", new Thickness(14, 8));
            btn.FontSize = 16;
            btn.FontWeight = FontWeight.Bold;
            btn.CornerRadius = new CornerRadius(0);
            btn.MinWidth = 40;
            btn.Click += (_, _) => SetSize(groupSize + delta);
            return btn;
        }

        var valueCell = new Border
        {
            Background = AppTheme.Brush(AppTheme.Surface),
            BorderBrush = AppTheme.Brush(AppTheme.Line),
            BorderThickness = new Thickness(1, 0),
            Child = sizeValue
        };

        var stepperRow = new StackPanel { Orientation = Orientation.Horizontal };
        stepperRow.Children.Add(StepButton("\u2212", -1));   // minus sign
        stepperRow.Children.Add(valueCell);
        stepperRow.Children.Add(StepButton("+", +1));

        var sizeInput = new Border
        {
            Background = AppTheme.Brush(AppTheme.Raised),
            BorderBrush = AppTheme.Brush(AppTheme.Line),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            VerticalAlignment = VerticalAlignment.Center,
            Child = stepperRow
        };

        var generateBtn = AppTheme.Btn("Generate Groups", "primary");
        generateBtn.Click += async (_, _) =>
        {
            try
            {
                // Let any in-flight load finish so it cannot overwrite the groups we create.
                await _viewModel.WaitForPendingLoadsAsync();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
            }

            _viewModel.GroupSize = groupSize;

            // Clearing first guarantees the status banner sees a change, even when the
            // same message ("Created 3 group(s)") is reported twice in a row.
            _viewModel.StatusMessage = string.Empty;
            _viewModel.GenerateGroups();
        };

        var clearBtn = AppTheme.Btn("Clear");
        clearBtn.Click += (_, _) =>
        {
            _viewModel.Groups.Clear();
            _viewModel.StatusMessage = "Cleared generated groups";
        };

        topBar.Children.Add(sizeLabel);
        topBar.Children.Add(sizeInput);
        topBar.Children.Add(generateBtn);
        topBar.Children.Add(clearBtn);

        Grid.SetRow(topBar, 0);
        rootGrid.Children.Add(topBar);

        _groupsPanel = new WrapPanel
        {
            Orientation = Orientation.Horizontal
        };

        var scrollViewer = new ScrollViewer
        {
            Content = _groupsPanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        Grid.SetRow(scrollViewer, 1);
        rootGrid.Children.Add(scrollViewer);

        return rootGrid;
    }

    private void RefreshGroups()
    {
        if (_groupsPanel == null) return;

        _groupsPanel.Children.Clear();

        foreach (var group in _viewModel.Groups)
        {
            _groupsPanel.Children.Add(BuildGroupCard(group));
        }
    }

    private Control BuildGroupCard(StudentGroup group)
    {
        var groupBorder = new Border
        {
            Background = AppTheme.Brush("#11201B"),
            BorderBrush = AppTheme.Brush("#1F3830"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Margin = new Thickness(0, 0, 14, 14),
            MinWidth = 240,
            MaxWidth = 340,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };

        var stack = new StackPanel { Spacing = 10 };

        string title = string.IsNullOrWhiteSpace(group.DisplayName)
            ? "Group"
            : group.DisplayName;

        stack.Children.Add(new TextBlock
        {
            Text = title.ToUpperInvariant(),
            FontWeight = FontWeight.Bold,
            FontSize = 12,
            Foreground = AppTheme.Brush(AppTheme.AccentInk)
        });

        stack.Children.Add(new Border
        {
            Height = 1,
            Background = AppTheme.Brush("#1F3830"),
            Margin = new Thickness(0, 2)
        });

        var membersStack = new StackPanel { Spacing = 6 };
        var members = group.GroupMembers ?? ImmutableList<Student>.Empty;

        foreach (var member in members)
        {
            membersStack.Children.Add(new TextBlock
            {
                Text = member.ToString(),
                FontSize = 13,
                Foreground = AppTheme.Brush(AppTheme.Ink)
            });
        }

        if (members.Count == 0)
        {
            membersStack.Children.Add(new TextBlock
            {
                Text = "No members",
                FontSize = 13,
                Foreground = AppTheme.Brush("#8FB3A8")
            });
        }

        stack.Children.Add(membersStack);
        groupBorder.Child = stack;

        return groupBorder;
    }
}