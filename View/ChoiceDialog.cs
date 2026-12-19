using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace ClassAideApp.View;

public enum ChoiceResult
{
    Cancelled,
    Primary,
    Secondary
}

/// <summary>
/// Three-way prompt: a primary action, a secondary action and Cancel.
/// Escape, the window close button and Cancel all return <see cref="ChoiceResult.Cancelled"/>,
/// so dismissing the dialog never triggers either action by accident.
/// </summary>
public class ChoiceDialog : Window
{
    private readonly TaskCompletionSource<ChoiceResult> _tcs = new();

    public ChoiceDialog(
        string title,
        string message,
        string primaryText,
        string secondaryText,
        string cancelText = "Cancel")
    {
        AppTheme.ConfigureDialog(this, title, 440);

        var headingRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Children =
            {
                new Border
                {
                    Width = 10,
                    Height = 10,
                    CornerRadius = new CornerRadius(5),
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = AppTheme.Brush(AppTheme.AccentInk)
                },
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

        var cancelBtn = AppTheme.Btn(cancelText, "ghost");
        cancelBtn.Click += (_, _) => Finish(ChoiceResult.Cancelled);

        var secondaryBtn = AppTheme.Btn(secondaryText);
        secondaryBtn.Click += (_, _) => Finish(ChoiceResult.Secondary);

        var primaryBtn = AppTheme.Btn(primaryText, "primary");
        primaryBtn.Click += (_, _) => Finish(ChoiceResult.Primary);

        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 12,
            Children = { headingRow, messageBlock, AppTheme.ButtonRow(cancelBtn, secondaryBtn, primaryBtn) }
        };

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Finish(ChoiceResult.Cancelled);
            }
        };

        Opened += (_, _) => primaryBtn.Focus();
        Closed += (_, _) => _tcs.TrySetResult(ChoiceResult.Cancelled);
    }

    private void Finish(ChoiceResult result)
    {
        _tcs.TrySetResult(result);
        Close();
    }

    public async Task<ChoiceResult> ShowDialogAsync(Window owner)
    {
        await ShowDialog(owner);
        return await _tcs.Task;
    }
}
