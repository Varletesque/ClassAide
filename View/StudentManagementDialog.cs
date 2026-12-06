using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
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
        Width = 560;
        Height = 550;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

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
                Console.WriteLine($"LoadStudentsAsync failed: {ex}");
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
            Console.WriteLine($"ShowDialog failed: {ex.Message}");
            _tcs.TrySetResult(false);
        }
        return _tcs.Task;
    }

    private Control BuildUI()
    {
        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            Margin = new Thickness(16)
        };

        // ── ROW 0: INPUT + ADD ──
        var inputRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Margin = new Thickness(0, 0, 0, 12)
        };

        var studentNumberInput = new TextBox { PlaceholderText = "Student #", Width = 110 };
        var firstNameInput = new TextBox { PlaceholderText = "First Name", Width = 115 };
        var middleInput = new TextBox { PlaceholderText = "M.I.", Width = 55 };
        var lastNameInput = new TextBox { PlaceholderText = "Last Name", Width = 115 };

        var addBtn = new Button
        {
            Content = "Add",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            Padding = new Thickness(14, 6)
        };

        inputRow.Children.Add(studentNumberInput);
        inputRow.Children.Add(firstNameInput);
        inputRow.Children.Add(middleInput);
        inputRow.Children.Add(lastNameInput);
        inputRow.Children.Add(addBtn);
        Grid.SetRow(inputRow, 0);
        rootGrid.Children.Add(inputRow);

        // ── ROW 1: SCROLLABLE STUDENT LIST ──
        var studentList = new ListBox
        {
            Background = new SolidColorBrush(Color.Parse("#252526")),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(6),
            ItemsPanel = new FuncTemplate<Panel>(() => new StackPanel())!
        };

        studentList.ItemsSource = _viewModel.Students;

        studentList.ItemTemplate = new FuncDataTemplate<Student>((student, _) =>
        {
            if (student == null) return new Border { Height = 0 };

            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };

            var nameBlock = new TextBlock
            {
                Text = $"{student.StudentNumber} — {student}",
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 4, 0, 4)
            };
            Grid.SetColumn(nameBlock, 0);
            row.Children.Add(nameBlock);

            var removeBtn = new Button
            {
                Content = "⌧",
                Width = 24,
                Height = 24,
                Padding = new Thickness(0),
                Background = new SolidColorBrush(Color.Parse("#FF4C4C")),
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center,
                [!Button.IsEnabledProperty] = new Binding(nameof(CourseViewModel.CanRemoveStudents))
            };
            removeBtn.Click += async (_, _) =>
            {
                await _viewModel.RemoveStudentAsync(student);
            };
            Grid.SetColumn(removeBtn, 1);
            row.Children.Add(removeBtn);

            return row;
        });

        Grid.SetRow(studentList, 1);
        rootGrid.Children.Add(studentList);

        // ── ROW 2: CLOSE BUTTONS ──
        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 12, 0, 0)
        };

        var saveBtn = new Button
        {
            Content = "Done",
            Padding = new Thickness(16, 6),
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White
        };

        var cancelBtn = new Button
        {
            Content = "Cancel",
            Padding = new Thickness(16, 6),
            Background = new SolidColorBrush(Color.Parse("#7d2e2e")),
            Foreground = Brushes.White
        };

        buttonRow.Children.Add(cancelBtn);
        buttonRow.Children.Add(saveBtn);
        Grid.SetRow(buttonRow, 2);
        rootGrid.Children.Add(buttonRow);

        // ── EVENT HANDLERS ──
        addBtn.Click += async (_, _) =>
        {
            _viewModel.NewStudentNumber = studentNumberInput.Text?.Trim() ?? "";
            _viewModel.NewFirstName = firstNameInput.Text?.Trim() ?? "";
            _viewModel.NewMiddleName = middleInput.Text?.Trim() ?? "";
            _viewModel.NewLastName = lastNameInput.Text?.Trim() ?? "";

            await _viewModel.AddStudentAsync();

            if (string.IsNullOrEmpty(_viewModel.NewStudentNumber))
            {
                studentNumberInput.Text = "";
                firstNameInput.Text = "";
                middleInput.Text = "";
                lastNameInput.Text = "";
            }
        };

        saveBtn.Click += (_, _) =>
        {
            _tcs.TrySetResult(true);
            Close();
        };

        cancelBtn.Click += (_, _) =>
        {
            _tcs.TrySetResult(false);
            Close();
        };

        return rootGrid;
    }
}