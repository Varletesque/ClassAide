using System;
using System.Collections.Specialized;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using ClassAideApp.Model;
using ClassAideApp.ViewModel;

namespace ClassAideApp.View;

public class StudentManagementDialog : Window
{
    private readonly TaskCompletionSource<bool> _tcs = new();
    private readonly Course _course;
    private readonly ClassViewModel _viewModel;

    private TextBlock _countText = null!;
    private TextBlock _emptyText = null!;

    public StudentManagementDialog(Course course, ClassViewModel viewModel)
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
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = AppTheme.Brush(AppTheme.DialogBg);
        Styles.Add(AppTheme.Create());

        Content = BuildUI();

        if (_viewModel.Students is INotifyCollectionChanged students)
        {
            NotifyCollectionChangedEventHandler onChanged = (_, _) => Dispatcher.UIThread.Post(UpdateRosterState);
            students.CollectionChanged += onChanged;
            Closed += (_, _) => students.CollectionChanged -= onChanged;
        }

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Finish(true);
            }
        };

        Opened += async (_, _) =>
        {
            try
            {
                if (_viewModel.SelectedCourse?.ID != _course.ID)
                    _viewModel.SelectedCourse = _course;
                await _viewModel.WaitForPendingLoadsAsync();
                UpdateRosterState();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Failed to load students: {ex}");
            }
        };

        Closed += (_, _) => _tcs.TrySetResult(true);
    }

    public async Task<bool> ShowDialogAsync(Window parent)
    {
        try
        {
            await ShowDialog(parent);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ShowDialog failed: {ex.Message}");
            _tcs.TrySetResult(true);
        }
        return await _tcs.Task;
    }

    private void Finish(bool result)
    {
        _tcs.TrySetResult(result);
        Close();
    }

    private void UpdateRosterState()
    {
        int count = _viewModel.Students?.Count ?? 0;
        _countText.Text = count == 1 ? "1 student enrolled" : $"{count} students enrolled";
        _emptyText.IsVisible = count == 0;
    }

    private Control BuildUI()
    {
        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto, Auto, *, Auto"),
            Margin = new Thickness(24)
        };

        _countText = new TextBlock
        {
            FontSize = 12.5,
            Foreground = AppTheme.Brush(AppTheme.Muted)
        };

        var header = AppTheme.Heading($"{_course.Code} — Student Roster");
        header.Children.Add(_countText);
        header.Margin = new Thickness(0, 0, 0, 16);
        Grid.SetRow(header, 0);
        rootGrid.Children.Add(header);

        Control inputSection = BuildInputRow(
            out var studentNumberInput,
            out var firstNameInput,
            out var middleInput,
            out var lastNameInput,
            out var addBtn);
        Grid.SetRow(inputSection, 1);
        rootGrid.Children.Add(inputSection);

        Control listSection = BuildStudentList();
        Grid.SetRow(listSection, 2);
        rootGrid.Children.Add(listSection);

        Control footerSection = BuildFooterButtons();
        Grid.SetRow(footerSection, 3);
        rootGrid.Children.Add(footerSection);

        bool isAdding = false;

        async Task AddStudentFromInputsAsync()
        {
            // Two quick Enter presses must not start two adds with the same data.
            if (isAdding) return;
            isAdding = true;
            addBtn.IsEnabled = false;

            try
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
                    studentNumberInput.Focus();
                }
            }
            catch (Exception ex)
            {
                _viewModel.StatusMessage = $"Couldn't add student: {ex.Message}";
            }
            finally
            {
                isAdding = false;
                addBtn.IsEnabled = true;
            }
        }

        addBtn.Click += async (_, _) => await AddStudentFromInputsAsync();

        foreach (var box in new[] { studentNumberInput, firstNameInput, middleInput, lastNameInput })
        {
            box.KeyDown += async (_, e) =>
            {
                if (e.Key != Key.Enter) return;
                e.Handled = true;
                await AddStudentFromInputsAsync();
            };
        }

        Opened += (_, _) => studentNumberInput.Focus();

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
            ColumnSpacing = 8,
            Margin = new Thickness(0, 0, 0, 14)
        };

        studentNumberInput = AppTheme.Input("Student #");
        Grid.SetColumn(studentNumberInput, 0);
        inputGrid.Children.Add(studentNumberInput);

        firstNameInput = AppTheme.Input("First name");
        Grid.SetColumn(firstNameInput, 1);
        inputGrid.Children.Add(firstNameInput);

        middleInput = AppTheme.Input("M.I.");
        Grid.SetColumn(middleInput, 2);
        inputGrid.Children.Add(middleInput);

        lastNameInput = AppTheme.Input("Last name");
        Grid.SetColumn(lastNameInput, 3);
        inputGrid.Children.Add(lastNameInput);

        addBtn = AppTheme.Btn("+ Add", "primary");
        addBtn.VerticalAlignment = VerticalAlignment.Stretch;
        Grid.SetColumn(addBtn, 4);
        inputGrid.Children.Add(addBtn);

        return inputGrid;
    }

    private Control BuildStudentList()
    {
        var studentList = new ListBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            ItemsSource = _viewModel.Students,
            ItemsPanel = new FuncTemplate<Panel>(() => new StackPanel())!
        };

        ScrollViewer.SetHorizontalScrollBarVisibility(studentList, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(studentList, ScrollBarVisibility.Auto);

        var itemStyle = new Style(x => x.OfType<ListBoxItem>());
        itemStyle.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        itemStyle.Setters.Add(new Setter(PaddingProperty, new Thickness(0)));
        itemStyle.Setters.Add(new Setter(MarginProperty, new Thickness(0)));
        studentList.Styles.Add(itemStyle);

        studentList.ItemTemplate = new FuncDataTemplate<Student>((student, _) =>
        {
            if (student is null) return new Border { Height = 0 };
            return BuildStudentRow(student);
        });

        _emptyText = new TextBlock
        {
            Text = "No students yet. Add the first one above.",
            FontSize = 13.5,
            Foreground = AppTheme.Brush(AppTheme.Muted),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false
        };

        var listFrame = new Border
        {
            Background = AppTheme.Brush("#1C1C20"),
            BorderBrush = AppTheme.Brush(AppTheme.Line),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            Child = new Grid { Children = { _emptyText, studentList } }
        };

        return listFrame;
    }

    private Control BuildStudentRow(Student student)
    {
        var rowGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto, *, Auto"),
            ColumnSpacing = 14
        };

        var numberBlock = new TextBlock
        {
            Text = student.StudentNumber,
            Width = 110,
            FontSize = 12.5,
            Foreground = AppTheme.Brush(AppTheme.Muted),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(numberBlock, 0);
        rowGrid.Children.Add(numberBlock);

        var nameBlock = new TextBlock
        {
            Text = student.ToString(),
            Foreground = AppTheme.Brush(AppTheme.Ink),
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        Grid.SetColumn(nameBlock, 1);
        rowGrid.Children.Add(nameBlock);

        var removeBtn = AppTheme.Btn("Remove", "danger-ghost", new Thickness(10, 5));
        removeBtn.FontSize = 12;

        // List items carry a Student as DataContext, so point the binding at the view model.
        removeBtn[!Button.IsEnabledProperty] = new Binding(nameof(ClassViewModel.CanRemoveStudents))
        {
            Source = _viewModel
        };
        // Only explain the restriction when it actually applies.
        removeBtn[!ToolTip.TipProperty] = new Binding(nameof(ClassViewModel.CanRemoveStudents))
        {
            Source = _viewModel,
            Converter = new FuncValueConverter<bool, object?>(canRemove =>
                canRemove ? "Remove from class" : "Students can't be removed while a saved session is open")
        };
        ToolTip.SetShowOnDisabled(removeBtn, true);
        removeBtn.Click += async (_, _) =>
        {
            var confirm = new ConfirmDialog(
                "Remove Student",
                $"Remove {student} from this class? They are deleted from the class roster.",
                "Remove",
                isDestructive: true);
            if (!await confirm.ShowDialogAsync(this)) return;

            await _viewModel.RemoveStudentAsync(student);
        };
        Grid.SetColumn(removeBtn, 2);
        rowGrid.Children.Add(removeBtn);

        return new Border
        {
            Background = AppTheme.Brush(AppTheme.Raised),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(14, 8),
            Margin = new Thickness(0, 0, 0, 6),
            Child = rowGrid
        };
    }

    private Control BuildFooterButtons()
    {
        // Students are added and removed immediately, so there is nothing to cancel.
        var doneBtn = AppTheme.Btn("Done", "primary", new Thickness(24, 8));
        doneBtn.Click += (_, _) => Finish(true);

        var row = AppTheme.ButtonRow(doneBtn);
        row.Margin = new Thickness(0, 16, 0, 0);
        return row;
    }
}