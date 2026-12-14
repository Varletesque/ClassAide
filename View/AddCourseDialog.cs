using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassAideApp.Model;

namespace ClassAideApp.View;

public class AddCourseDialog : Window
{
    private readonly TaskCompletionSource<Course?> _tcs = new();

    public AddCourseDialog()
    {
        Title = "Add New Course";
        Width = 380;
        Height = 270;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        CanResize = false;
        Background = new SolidColorBrush(Color.Parse("#252528"));

        var panel = new StackPanel
        {
            Margin = new Thickness(22),
            Spacing = 10
        };

        var codeBox = new TextBox
        {
            PlaceholderText = "Course Code (e.g., CS101)",
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 8)
        };

        var nameBox = new TextBox
        {
            PlaceholderText = "Course Name (e.g., Software Dev)",
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 8)
        };

        var errorText = new TextBlock
        {
            Text = string.Empty,
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.Parse("#FF5252")),
            IsVisible = false
        };

        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 8, 0, 0)
        };

        var cancelBtn = new Button
        {
            Content = "Cancel",
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(14, 8)
        };
        cancelBtn.Click += (_, _) =>
        {
            _tcs.TrySetResult(null);
            Close();
        };

        var saveBtn = new Button
        {
            Content = "Save",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(16, 8)
        };
        saveBtn.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(codeBox.Text) || string.IsNullOrWhiteSpace(nameBox.Text))
            {
                errorText.Text = "Both course code and course name are required.";
                errorText.IsVisible = true;
                return;
            }

            var newCourse = new Course(codeBox.Text.Trim(), nameBox.Text.Trim());
            _tcs.TrySetResult(newCourse);
            Close();
        };

        buttonRow.Children.Add(cancelBtn);
        buttonRow.Children.Add(saveBtn);

        panel.Children.Add(new TextBlock { Text = "Course Code", Foreground = Brushes.White, FontWeight = FontWeight.SemiBold });
        panel.Children.Add(codeBox);
        panel.Children.Add(new TextBlock { Text = "Course Name", Foreground = Brushes.White, FontWeight = FontWeight.SemiBold });
        panel.Children.Add(nameBox);
        panel.Children.Add(errorText);
        panel.Children.Add(buttonRow);

        Content = panel;
        Closed += (_, _) => _tcs.TrySetResult(null);
    }

    public async Task<Course?> ShowDialogAsync(Window owner)
    {
        await ShowDialog(owner);
        return await _tcs.Task;
    }
}