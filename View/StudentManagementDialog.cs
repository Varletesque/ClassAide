using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

public class StudentManagementDialog : Window
{
    private readonly TaskCompletionSource<bool> _tcs = new();
    private readonly Course _course;
    private readonly CourseViewModel _viewModel;

    public StudentManagementDialog(Course course, CourseViewModel viewModel)
    {
        _course = course;
        _viewModel = viewModel;
        DataContext = _viewModel;

        Title = $"Manage Students - {course.Code}";
        Width = 740;
        Height = 620;
        MinWidth = 680;
        MinHeight = 520;
        CanResize = true;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.Parse("#2D2D30"));

        Content = BuildUI();

        Opened += async (_, _) =>
        {
            try
            {
                _viewModel.SelectedCourse = _course;
                await _viewModel.WaitForPendingLoadsAsync();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Failed to load students: {ex}");
            }
        };
    }

    public Task<bool> ShowDialogAsync(Window parent)
    {
        try
        {
            ShowDialog(parent);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ShowDialog failed: {ex.Message}");
            _tcs.TrySetResult(false);
        }
        return _tcs.Task;
    }

    private Control BuildUI()
    {
        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, Auto, *, Auto"),
            Margin = new Thickness(20)
        };

        var titleText = new TextBlock
        {
            Text = $"{_course.Code} — Student Roster",
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            Margin = new Thickness(0, 0, 0, 14)
        };
        Grid.SetRow(titleText, 0);
        rootGrid.Children.Add(titleText);

        Control inputSection = BuildInputRow(out var studentNumberInput, out var firstNameInput, out var middleInput, out var lastNameInput, out var addBtn);
        Grid.SetRow(inputSection, 1);
        rootGrid.Children.Add(inputSection);

        Control listSection = BuildStudentList();
        Grid.SetRow(listSection, 2);
        rootGrid.Children.Add(listSection);

        Control footerSection = BuildFooterButtons();
        Grid.SetRow(footerSection, 3);
        rootGrid.Children.Add(footerSection);

        addBtn.Click += async (_, _) =>
        {
            _viewModel.NewStudentNumber = studentNumberInput.Text?.Trim() ?? string.Empty;
            _viewModel.NewFirstName = firstNameInput.Text?.Trim() ?? string.Empty;
            _viewModel.NewMiddleName = middleInput.Text?.Trim() ?? string.Empty;
            _viewModel.NewLastName = lastNameInput.Text?.Trim() ?? string.Empty;

            await _viewModel.AddStudentAsync();

            if (string.IsNullOrEmpty(_viewModel.NewStudentNumber))
            {
                studentNumberInput.Text = string.Empty;
                firstNameInput.Text = string.Empty;
                middleInput.Text = string.Empty;
                lastNameInput.Text = string.Empty;
            }
        };

        return rootGrid;
    }

    private static Control BuildInputRow(
        out TextBox studentNumberInput,
        out TextBox firstNameInput,
        out TextBox middleInput,
        out TextBox lastNameInput,
        out Button addBtn)
    {
        var inputGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("1.2*, 1.3*, 0.7*, 1.3*, Auto"),
            Margin = new Thickness(0, 0, 0, 14)
        };

        studentNumberInput = CreateInputBox("Student #", new Thickness(0, 0, 8, 0));
        Grid.SetColumn(studentNumberInput, 0);
        inputGrid.Children.Add(studentNumberInput);

        firstNameInput = CreateInputBox("First Name", new Thickness(0, 0, 8, 0));
        Grid.SetColumn(firstNameInput, 1);
        inputGrid.Children.Add(firstNameInput);

        middleInput = CreateInputBox("M.I.", new Thickness(0, 0, 8, 0));
        Grid.SetColumn(middleInput, 2);
        inputGrid.Children.Add(middleInput);

        lastNameInput = CreateInputBox("Last Name", new Thickness(0, 0, 8, 0));
        Grid.SetColumn(lastNameInput, 3);
        inputGrid.Children.Add(lastNameInput);

        addBtn = new Button
        {
            Content = "+ Add",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(16, 8),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(addBtn, 4);
        inputGrid.Children.Add(addBtn);

        return inputGrid;
    }

    private static TextBox CreateInputBox(string placeholder, Thickness margin)
    {
        return new TextBox
        {
            Watermark = placeholder, // Fixed from PlaceholderText
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            WatermarkForeground = new SolidColorBrush(Color.Parse("#A0A0A0")), // Fixed from PlaceholderForeground
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 8),
            Margin = margin
        };
    }

    private Control BuildStudentList()
    {
        var studentList = new ListBox
        {
            Background = new SolidColorBrush(Color.Parse("#252526")),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8),
            ItemsSource = _viewModel.Students,
            ItemsPanel = new FuncTemplate<Panel>(() => new StackPanel())!
        };

        ScrollViewer.SetHorizontalScrollBarVisibility(studentList, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(studentList, ScrollBarVisibility.Auto);

        var itemStyle = new Style(x => x.OfType<ListBoxItem>());
        itemStyle.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        itemStyle.Setters.Add(new Setter(PaddingProperty, new Thickness(0)));
        studentList.Styles.Add(itemStyle);

        studentList.ItemTemplate = new FuncDataTemplate<Student>((student, _) =>
        {
            if (student is null) return new Border { Height = 0 };
            return BuildStudentRow(student);
        });

        return studentList;
    }

    private Control BuildStudentRow(Student student)
    {
        var rowBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 8),
            Margin = new Thickness(0, 0, 0, 6)
        };

        var rowGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*, Auto")
        };

        var nameBlock = new TextBlock
        {
            Text = $"{student.StudentNumber} — {student}",
            Foreground = Brushes.White,
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(nameBlock, 0);
        rowGrid.Children.Add(nameBlock);

        var removeBtn = new Button
        {
            Content = "⌧",
            Width = 28,
            Height = 28,
            Padding = new Thickness(0),
            Background = new SolidColorBrush(Color.Parse("#FF4C4C")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(4),
            VerticalAlignment = VerticalAlignment.Center,
            [!Button.IsEnabledProperty] = new Binding(nameof(CourseViewModel.CanRemoveStudents))
        };
        removeBtn.Click += async (_, _) => await _viewModel.RemoveStudentAsync(student);

        Grid.SetColumn(removeBtn, 1);
        rowGrid.Children.Add(removeBtn);

        rowBorder.Child = rowGrid;
        return rowBorder;
    }

    private Control BuildFooterButtons()
    {
        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 10,
            Margin = new Thickness(0, 14, 0, 0)
        };

        var cancelBtn = new Button
        {
            Content = "Cancel",
            Padding = new Thickness(18, 8),
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(6)
        };
        cancelBtn.Click += (_, _) =>
        {
            _tcs.TrySetResult(false);
            Close();
        };

        var doneBtn = new Button
        {
            Content = "Done",
            Padding = new Thickness(18, 8),
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6)
        };
        doneBtn.Click += (_, _) =>
        {
            _tcs.TrySetResult(true);
            Close();
        };

        buttonRow.Children.Add(cancelBtn);
        buttonRow.Children.Add(doneBtn);

        return buttonRow;
    }
}