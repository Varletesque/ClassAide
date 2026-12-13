using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

public class GroupMakerView : UserControl
{
    private readonly CourseViewModel _viewModel;
    private WrapPanel _groupsPanel = null!;

    public GroupMakerView(CourseViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = _viewModel;

        Content = BuildLayout();

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.Groups.CollectionChanged += OnGroupsCollectionChanged;

        this.DetachedFromVisualTree += (_, _) => 
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.Groups.CollectionChanged -= OnGroupsCollectionChanged;
        };
        
        RefreshGroups();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CourseViewModel.Groups))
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
            RowDefinitions = new RowDefinitions("Auto, *, Auto"),
            Margin = new Thickness(24, 16)
        };

        var topBar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Margin = new Thickness(0, 0, 0, 16)
        };

        var sizeLabel = new TextBlock
        {
            Text = "Group Size:",
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center,
            FontWeight = FontWeight.Bold
        };

        var sizeInput = new TextBox
        {
            Width = 60,
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8, 4),
            VerticalAlignment = VerticalAlignment.Center,
            [!TextBox.TextProperty] = new Binding(nameof(CourseViewModel.GroupSize))
            {
                Mode = BindingMode.TwoWay
            }
        };

        var generateBtn = new Button
        {
            Content = "GENERATE GROUPS",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(16, 8)
        };
        generateBtn.Click += (_, _) => GenerateEvenGroups();

        topBar.Children.Add(sizeLabel);
        topBar.Children.Add(sizeInput);
        topBar.Children.Add(generateBtn);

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

        var saveGroupsBtn = new Button
        {
            Content = "SAVE GROUPS",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(20, 10),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        saveGroupsBtn.Click += async (_, _) => await _viewModel.SaveGroupsAsync();

        var footerGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto"),
            Margin = new Thickness(0, 0, 0, 0)
        };
        Grid.SetColumn(saveGroupsBtn, 1);
        footerGrid.Children.Add(saveGroupsBtn);

        Grid.SetRow(footerGrid, 2);
        rootGrid.Children.Add(footerGrid);

        return rootGrid;
    }

    private void GenerateEvenGroups()
    {
        var presentStudents = _viewModel.AttendanceList
            .Where(a => a.IsPresent)
            .Select(a => a.Student)
            .ToList();

        if (presentStudents.Count == 0)
        {
            _viewModel.StatusMessage = "No present students available to group";
            return;
        }

        if (_viewModel.GroupSize <= 0)
        {
            _viewModel.StatusMessage = "Group size must be at least 1";
            return;
        }

        var rng = new Random();
        var shuffled = presentStudents.OrderBy(_ => rng.Next()).ToList();

        int groupSize = _viewModel.GroupSize;
        int totalStudents = shuffled.Count;
        int numGroups = (int)Math.Ceiling((double)totalStudents / groupSize);
        
        int baseSize = totalStudents / numGroups;
        int remainder = totalStudents % numGroups;

        var newGroups = new List<StudentGroup>();
        int currentIndex = 0;

        for (int i = 0; i < numGroups; i++)
        {
            int currentGroupSize = baseSize + (i < remainder ? 1 : 0);
            var members = shuffled.Skip(currentIndex).Take(currentGroupSize).ToList();
            currentIndex += currentGroupSize;

            newGroups.Add(new StudentGroup(i + 1, members.ToImmutableList())); 
        }

        _viewModel.Groups.Clear();
        foreach (var group in newGroups)
        {
            _viewModel.Groups.Add(group);
        }

        _viewModel.StatusMessage = $"Created {newGroups.Count} even group(s)";
        
        Dispatcher.UIThread.Post(() => 
        {
            RefreshGroups();
        });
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
            Background = new SolidColorBrush(Color.Parse("#2D2D30")),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Margin = new Thickness(8),
            
            MinWidth = 250,
            MaxWidth = 350,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top 
        };

        var stack = new StackPanel { Spacing = 12 };

        string title = string.IsNullOrWhiteSpace(group.DisplayName) 
            ? "Group" 
            : group.DisplayName;

        stack.Children.Add(new TextBlock
        {
            Text = title.ToUpperInvariant(), 
            FontWeight = FontWeight.Bold,
            FontSize = 12,
            Foreground = Brushes.LightGray
        });

        stack.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(Color.Parse("#3A3A3D")), Margin = new Thickness(0, 4) });

        var membersStack = new StackPanel { Spacing = 6 };
        var members = group.GroupMembers ?? ImmutableList<Student>.Empty;
        
        foreach (var member in members)
        {
            membersStack.Children.Add(new TextBlock
            {
                Text = member.ToString(),
                FontSize = 13,
                Foreground = Brushes.White
            });
        }
        
        if (members.Count == 0)
        {
            membersStack.Children.Add(new TextBlock
            {
                Text = "No members",
                FontSize = 13,
                Foreground = Brushes.Gray
            });
        }

        stack.Children.Add(membersStack);
        groupBorder.Child = stack;

        return groupBorder;
    }
}