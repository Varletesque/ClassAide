using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace ClassAideApp.View;

public class ConfirmDialog : Window
{
    private readonly TaskCompletionSource<bool> _tcs = new();

    public ConfirmDialog(
        string title,
        string message,
        string confirmText = "Confirm",
        bool isDestructive = true,
        string cancelText = "Cancel")
    {
        AppTheme.ConfigureDialog(this, title, 420);

        var marker = new Border
        {
            Width = 10,
            Height = 10,
            CornerRadius = new CornerRadius(5),
            VerticalAlignment = VerticalAlignment.Center,
            Background = AppTheme.Brush(isDestructive ? AppTheme.DangerInk : AppTheme.AccentInk)
        };

        var headingRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Children =
            {
                marker,
                new TextBlock
                {
                    Text = title,
                    FontSize = 17,
                    FontWeight = FontWeight.Bold,
                    Foreground = AppTheme.Brush(AppTheme.Ink),
                    VerticalAlignment = VerticalAlignment.Center
                }
            }
        };

        var messageBlock = new TextBlock
        {
            Text = message,
            FontSize = 13.5,
            LineHeight = 20,
            Foreground = AppTheme.Brush(AppTheme.InkSoft),
            TextWrapping = TextWrapping.Wrap
        };

        var cancelBtn = AppTheme.Btn(cancelText);
        cancelBtn.Click += (_, _) => Finish(false);

        var confirmBtn = AppTheme.Btn(confirmText, isDestructive ? "danger" : "primary");
        confirmBtn.Click += (_, _) => Finish(true);

        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 12,
            Children = { headingRow, messageBlock, AppTheme.ButtonRow(cancelBtn, confirmBtn) }
        };

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Finish(false);
            }
        };

        // Destructive actions start on Cancel so a stray Enter cannot delete anything.
        Opened += (_, _) => (isDestructive ? cancelBtn : confirmBtn).Focus();
        Closed += (_, _) => _tcs.TrySetResult(false);
    }

    private void Finish(bool result)
    {
        _tcs.TrySetResult(result);
        Close();
    }

    public async Task<bool> ShowDialogAsync(Window owner)
    {
        await ShowDialog(owner);
        return await _tcs.Task;
    }
}
