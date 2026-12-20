using System;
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
        ToolTip.SetTip(this, text);

        var resolvedTone = tone ?? InferTone(text);

        var (bg, border, fg, dot) = resolvedTone switch
        {
            StatusTone.Info    => ("#0F2A27", "#665EEAD4", "#C7FBF1", "#5EEAD4"),
            StatusTone.Warning => ("#2B2112", "#66F2A94B", "#F6D9A6", "#F2A94B"),
            StatusTone.Error   => ("#3A1420", "#66FB7185", "#FECDD3", "#FB7185"),
            _                  => ("#0D1915", "#558FB3A8", "#D3EBE3", "#8FB3A8")
        };

        Background = AppTheme.Brush(bg);
        BorderBrush = AppTheme.Brush(border);
        _label.Foreground = AppTheme.Brush(fg);
        _dot.Fill = AppTheme.Brush(dot);
    }

    private static StatusTone InferTone(string text)
    {
        var lower = text.ToLowerInvariant();
        if (lower.Contains("fail") || lower.Contains("error") || lower.Contains("invalid") || lower.Contains("unable")
            || lower.Contains("couldn't") || lower.Contains("can't") || lower.Contains("could not"))
            return StatusTone.Error;
        if (lower.Contains("warn") || lower.Contains("missing") || lower.StartsWith("no ", StringComparison.Ordinal) || lower.EndsWith("are empty", StringComparison.Ordinal)
            || lower.Contains("must be") || lower.Contains("not found") || lower.Contains("already"))
            return StatusTone.Warning;
        if (lower.Contains("saved") || lower.Contains("added") || lower.Contains("updated") || lower.Contains("loaded")
            || lower.Contains("created") || lower.Contains("picked") || lower.Contains("awarded")
            || lower.Contains("exported") || lower.Contains("cleared") || lower.Contains("deleted")
            || lower.Contains("removed") || lower.Contains("recorded"))
            return StatusTone.Info;
        return StatusTone.Neutral;
    }
}
