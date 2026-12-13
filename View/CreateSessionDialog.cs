using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using System;

public class CreateSessionDialog : Window
{
    private readonly TaskCompletionSource<string?> _tcs = new();

    public CreateSessionDialog()
    {
        Title = "New Session";
        Width = 300;
        Height = 180;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        CanResize = false;
        Background = new SolidColorBrush(Color.Parse("#2D2D30"));

        var panel = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 16
        };

        panel.Children.Add(new TextBlock 
        { 
            Text = "Enter the date for the new session:", 
            Foreground = Brushes.White 
        });

        // Pre-fill with today's date
        var dateBox = new TextBox 
        { 
            Text = DateTime.Today.ToString("yyyy-MM-dd"),
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 6)
        };
        panel.Children.Add(dateBox);

        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
        };

        var cancelBtn = new Button { Content = "Cancel", Background = new SolidColorBrush(Color.Parse("#3A3A3D")), Foreground = Brushes.White };
        cancelBtn.Click += (_, _) => 
        {
            _tcs.SetResult(null);
            Close();
        };

        var confirmBtn = new Button
        {
            Content = "Confirm",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold
        };
        confirmBtn.Click += (_, _) =>
        {
            // Basic validation to ensure it's a valid date format
            if (DateTime.TryParse(dateBox.Text, out _))
            {
                _tcs.SetResult(dateBox.Text?.Trim());
                Close();
            }
        };

        buttonRow.Children.Add(cancelBtn);
        buttonRow.Children.Add(confirmBtn);
        panel.Children.Add(buttonRow);

        Content = panel;
    }

    public Task<string?> ShowDialogAsync(Window owner)
    {
        ShowDialog(owner);
        return _tcs.Task;
    }
}