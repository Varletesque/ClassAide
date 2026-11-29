using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ClassAideApp.Model;

public class AddCourseDialog : Window
{
    // We use a TaskCompletionSource to await the result of the dialog
    private readonly TaskCompletionSource<Course?> _tcs = new();

    public AddCourseDialog()
    {
        Title = "Add New Course";
        Width = 350;
        Height = 250;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        CanResize = false;
        Background = new SolidColorBrush(Color.Parse("#2D2D30"));

        var panel = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 12
        };

        // Inputs
        var codeBox = new TextBox { PlaceholderText = "Course Code (e.g., CS101)" };
        var nameBox = new TextBox { PlaceholderText = "Course Name (e.g., Software Dev)" };

        // Buttons
        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
        };

        var cancelBtn = new Button { Content = "Cancel" };
        cancelBtn.Click += (_, _) => 
        {
            _tcs.SetResult(null); // Return null if cancelled
            Close();
        };

        var saveBtn = new Button
        {
            Content = "Save",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White
        };
        saveBtn.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(codeBox.Text) || string.IsNullOrWhiteSpace(nameBox.Text))
                return; // Don't close if inputs are empty

            var newCourse = new Course(codeBox.Text.Trim(), nameBox.Text.Trim());
            _tcs.SetResult(newCourse); // Return the new course
            Close();
        };

        buttonRow.Children.Add(cancelBtn);
        buttonRow.Children.Add(saveBtn);

        panel.Children.Add(new TextBlock { Text = "Course Code:", Foreground = Brushes.White });
        panel.Children.Add(codeBox);
        panel.Children.Add(new TextBlock { Text = "Course Name:", Foreground = Brushes.White });
        panel.Children.Add(nameBox);
        panel.Children.Add(buttonRow);

        Content = panel;
    }

    // This method allows the MainWindow to wait for the dialog to close
    public Task<Course?> ShowDialogAsync(Window owner)
    {
        ShowDialog(owner);
        return _tcs.Task;
    }
}