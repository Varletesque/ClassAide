using System;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace ClassAideApp.View;

public class CreateSessionDialog : Window
{
    private readonly TaskCompletionSource<string?> _tcs = new();

    public CreateSessionDialog()
    {
        Title = "New Session";
        Width = 340;
        Height = 215;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        CanResize = false;
        Background = new SolidColorBrush(Color.Parse("#252528"));

        var panel = new StackPanel
        {
            Margin = new Thickness(22),
            Spacing = 12
        };

        panel.Children.Add(new TextBlock
        {
            Text = "Session date (yyyy-MM-dd):",
            Foreground = Brushes.White,
            FontWeight = FontWeight.SemiBold
        });

        var dateBox = new TextBox
        {
            Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 8)
        };
        panel.Children.Add(dateBox);

        var errorText = new TextBlock
        {
            Text = string.Empty,
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.Parse("#FF5252")),
            IsVisible = false
        };
        panel.Children.Add(errorText);

        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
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

        var confirmBtn = new Button
        {
            Content = "Confirm",
            Background = new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(16, 8)
        };
        confirmBtn.Click += (_, _) =>
        {
            var raw = dateBox.Text?.Trim() ?? string.Empty;
            if (DateTime.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                || DateTime.TryParse(raw, CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed))
            {
                _tcs.TrySetResult(parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                Close();
            }
            else
            {
                errorText.Text = "Enter a valid date (e.g., 2026-12-14).";
                errorText.IsVisible = true;
            }
        };

        buttonRow.Children.Add(cancelBtn);
        buttonRow.Children.Add(confirmBtn);
        panel.Children.Add(buttonRow);

        Content = panel;
        Closed += (_, _) => _tcs.TrySetResult(null);
    }

    public async Task<string?> ShowDialogAsync(Window owner)
    {
        await ShowDialog(owner);
        return await _tcs.Task;
    }
}