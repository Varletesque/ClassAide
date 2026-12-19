using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using ClassAideApp.Model;

namespace ClassAideApp.View;

public class AddCourseDialog : Window
{
    private readonly TaskCompletionSource<Course?> _tcs = new();
    private readonly TextBox _codeBox;
    private readonly TextBox _nameBox;
    private readonly TextBlock _errorText;

    public AddCourseDialog()
    {
        AppTheme.ConfigureDialog(this, "Add New Course", 400);

        _codeBox = AppTheme.Input("e.g., CS101");
        _nameBox = AppTheme.Input("e.g., Software Development");

        _errorText = new TextBlock
        {
            FontSize = 12,
            Foreground = AppTheme.Brush(AppTheme.DangerInk),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0),
            IsVisible = false
        };
        _codeBox.TextChanged += (_, _) => _errorText.IsVisible = false;
        _nameBox.TextChanged += (_, _) => _errorText.IsVisible = false;

        var cancelBtn = AppTheme.Btn("Cancel");
        cancelBtn.Click += (_, _) => Finish(null);

        var saveBtn = AppTheme.Btn("Save Course", "primary");
        saveBtn.Click += (_, _) => TrySave();

        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Children =
            {
                AppTheme.Heading("Add New Course", "The code and name appear in your class list."),
                AppTheme.FieldGroup("Course Code", _codeBox),
                AppTheme.FieldGroup("Course Name", _nameBox),
                _errorText,
                AppTheme.ButtonRow(cancelBtn, saveBtn)
            }
        };

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Finish(null);
            }
            else if (e.Key == Key.Enter && e.Source is TextBox)
            {
                e.Handled = true;
                TrySave();
            }
        };

        Opened += (_, _) => _codeBox.Focus();
        Closed += (_, _) => _tcs.TrySetResult(null);
    }

    private void TrySave()
    {
        if (string.IsNullOrWhiteSpace(_codeBox.Text) || string.IsNullOrWhiteSpace(_nameBox.Text))
        {
            _errorText.Text = "Enter both a course code and a course name.";
            _errorText.IsVisible = true;
            (string.IsNullOrWhiteSpace(_codeBox.Text) ? _codeBox : _nameBox).Focus();
            return;
        }

        Finish(new Course(_codeBox.Text.Trim(), _nameBox.Text.Trim()));
    }

    private void Finish(Course? result)
    {
        _tcs.TrySetResult(result);
        Close();
    }

    public async Task<Course?> ShowDialogAsync(Window owner)
    {
        await ShowDialog(owner);
        return await _tcs.Task;
    }
}
