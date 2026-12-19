using System;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace ClassAideApp.View;

public class CreateSessionDialog : Window
{
    private readonly TaskCompletionSource<string?> _tcs = new();
    private readonly TextBox _dateBox;
    private readonly TextBlock _errorText;

    public CreateSessionDialog()
    {
        AppTheme.ConfigureDialog(this, "New Session", 380);

        _dateBox = AppTheme.Input("yyyy-MM-dd", Format(DateTime.Today));

        _errorText = new TextBlock
        {
            FontSize = 12,
            Foreground = AppTheme.Brush(AppTheme.DangerInk),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0),
            IsVisible = false
        };
        _dateBox.TextChanged += (_, _) => _errorText.IsVisible = false;

        var todayBtn = AppTheme.Btn("Today", "ghost", new Thickness(10, 5));
        todayBtn.Click += (_, _) => _dateBox.Text = Format(DateTime.Today);

        var yesterdayBtn = AppTheme.Btn("Yesterday", "ghost", new Thickness(10, 5));
        yesterdayBtn.Click += (_, _) => _dateBox.Text = Format(DateTime.Today.AddDays(-1));

        var quickPicks = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Margin = new Thickness(0, 8, 0, 0),
            Children = { todayBtn, yesterdayBtn }
        };

        var cancelBtn = AppTheme.Btn("Cancel");
        cancelBtn.Click += (_, _) => Finish(null);

        var confirmBtn = AppTheme.Btn("Create Session", "primary");
        confirmBtn.Click += (_, _) => TryConfirm();

        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Children =
            {
                AppTheme.Heading("New Session", "Each session is a dated record of attendance, groups and picks."),
                AppTheme.FieldGroup("Session date (yyyy-MM-dd)", _dateBox),
                quickPicks,
                _errorText,
                AppTheme.ButtonRow(cancelBtn, confirmBtn)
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
                TryConfirm();
            }
        };

        Opened += (_, _) =>
        {
            _dateBox.Focus();
            _dateBox.SelectAll();
        };
        Closed += (_, _) => _tcs.TrySetResult(null);
    }

    private static string Format(DateTime date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private void TryConfirm()
    {
        string raw = _dateBox.Text?.Trim() ?? string.Empty;
        if (DateTime.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            || DateTime.TryParse(raw, CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed))
        {
            Finish(Format(parsed));
            return;
        }

        _errorText.Text = "Enter a valid date, for example 2026-12-14.";
        _errorText.IsVisible = true;
    }

    private void Finish(string? result)
    {
        _tcs.TrySetResult(result);
        Close();
    }

    public async Task<string?> ShowDialogAsync(Window owner)
    {
        await ShowDialog(owner);
        return await _tcs.Task;
    }
}
