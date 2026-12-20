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
            StatusTone.Info    => ("#1B2230", "#667AA2F7", "#B4C6FC", "#7AA2F7"),
            StatusTone.Warning => ("#292218", "#66E0AF68", "#E6C896", "#E0AF68"),
            StatusTone.Error   => ("#2B1A20", "#66F7768E", "#F3A9B5", "#F7768E"),
            _                  => ("#202127", "#55A1A1AA", "#C4C7D0", "#9CA3AF")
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
        if (lower.Contains("warn") || lower.Contains("missing") || (lower.StartsWith("no ") || lower.Contains(" no ")) || lower.Contains("empty")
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