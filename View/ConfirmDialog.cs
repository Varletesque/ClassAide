using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace ClassAideApp.View;

public class ConfirmDialog : Window
{
    private readonly TaskCompletionSource<bool> _tcs = new();

    public ConfirmDialog(string title, string message, string confirmText = "Confirm", bool isDestructive = true)
    {
        Title = title;
        Width = 400;
        Height = 200;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        CanResize = false;
        Background = new SolidColorBrush(Color.Parse("#252528"));

        var titleBlock = new TextBlock
        {
            Text = title,
            FontSize = 17,
            FontWeight = FontWeight.Bold,
            Foreground = isDestructive
                ? new SolidColorBrush(Color.Parse("#FF5252"))
                : Brushes.White
        };

        var messageBlock = new TextBlock
        {
            Text = message,
            FontSize = 13.5,
            Foreground = new SolidColorBrush(Color.Parse("#D1D5DB")),
            TextWrapping = TextWrapping.Wrap
        };

        var cancelBtn = new Button
        {
            Content = "Cancel",
            Background = new SolidColorBrush(Color.Parse("#3A3A3D")),
            Foreground = Brushes.White,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(16, 8)
        };
        cancelBtn.Click += (_, _) =>
        {
            _tcs.TrySetResult(false);
            Close();
        };

        var confirmBtn = new Button
        {
            Content = confirmText,
            Background = isDestructive
                ? new SolidColorBrush(Color.Parse("#C62828"))
                : new SolidColorBrush(Color.Parse("#2E7D32")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(16, 8)
        };
        confirmBtn.Click += (_, _) =>
        {
            _tcs.TrySetResult(true);
            Close();
        };

        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 10,
            Margin = new Thickness(0, 8, 0, 0)
        };
        buttonRow.Children.Add(cancelBtn);
        buttonRow.Children.Add(confirmBtn);

        Content = new Border
        {
            Padding = new Thickness(22),
            Child = new StackPanel
            {
                Spacing = 12,
                Children = { titleBlock, messageBlock, buttonRow }
            }
        };

        Closed += (_, _) => _tcs.TrySetResult(false);
    }

    public async Task<bool> ShowDialogAsync(Window owner)
    {
        await ShowDialog(owner);
        return await _tcs.Task;
    }
}