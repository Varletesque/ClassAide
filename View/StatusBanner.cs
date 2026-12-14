using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;

namespace ClassAideApp.View;

public enum StatusTone
{
    Neutral,
    Info,
    Warning,
    Error
}

public sealed class StatusBanner : Border
{
    private readonly Ellipse _dot;
    private readonly TextBlock _label;

    public StatusBanner()
    {
        CornerRadius = new CornerRadius(8);
        BorderThickness = new Thickness(1);
        Padding = new Thickness(12, 6);
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;

    Transitions = new Transitions
    {
        new DoubleTransition
        {
            Property = OpacityProperty,
            Duration = TimeSpan.FromMilliseconds(350)
        }
    };

        _dot = new Ellipse
        {
            Width = 7,
            Height = 7,
            VerticalAlignment = VerticalAlignment.Center
        };

        _label = new TextBlock
        {
            FontSize = 12.5,
            FontWeight = FontWeight.Medium,
            LetterSpacing = 0.15,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        Child = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _dot, _label }
        };

        SetStatus("Workspace ready", StatusTone.Neutral);
    }

    public void SetStatus(string? message, StatusTone? tone = null)
    {
        var text = string.IsNullOrWhiteSpace(message) ? "Workspace ready" : message.Trim();
        _label.Text = text;

        var resolvedTone = tone ?? InferTone(text);

        // Distinct non-green tones: soft light outline + faded/muted foreground
        var (bg, border, fg, dot) = resolvedTone switch
        {
            StatusTone.Info    => ("#1B2230", "#7AA2F766", "#B4C6FC", "#7AA2F7"),
            StatusTone.Warning => ("#292218", "#E0AF6866", "#E6C896", "#E0AF68"),
            StatusTone.Error   => ("#2B1A20", "#F7768E66", "#F3A9B5", "#F7768E"),
            _                  => ("#202127", "#A1A1AA55", "#C4C7D0", "#9CA3AF")
        };

        Background = new SolidColorBrush(Color.Parse(bg));
        BorderBrush = new SolidColorBrush(Color.Parse(border));
        _label.Foreground = new SolidColorBrush(Color.Parse(fg));
        _dot.Fill = new SolidColorBrush(Color.Parse(dot));
    }

    private static StatusTone InferTone(string text)
    {
        var lower = text.ToLowerInvariant();
        if (lower.Contains("fail") || lower.Contains("error") || lower.Contains("invalid") || lower.Contains("unable"))
            return StatusTone.Error;
        if (lower.Contains("warn") || lower.Contains("missing") || lower.Contains("no ") || lower.Contains("empty"))
            return StatusTone.Warning;
        if (lower.Contains("saved") || lower.Contains("added") || lower.Contains("updated") || lower.Contains("loaded") || lower.Contains("created") || lower.Contains("picked"))
            return StatusTone.Info;
        return StatusTone.Neutral;
    }
}