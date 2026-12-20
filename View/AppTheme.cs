using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media.Immutable;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace ClassAideApp.View;

/// <summary>
/// Shared palette, button styles and small control factories so every window
/// and dialog looks the same and buttons get real hover / pressed feedback.
/// Add <c>Styles.Add(AppTheme.Create())</c> to each Window that uses the factories.
/// </summary>
public static class AppTheme
{
    // Surfaces
    public const string Canvas = "#18181B";
    public const string Surface = "#222226";
    public const string Raised = "#26262B";
    public const string Field = "#2C2C31";
    public const string Line = "#323238";
    public const string DialogBg = "#202024";

    // Text
    public const string Ink = "#F4F4F5";
    public const string InkSoft = "#D1D5DB";
    public const string Muted = "#9CA3AF";

    // Accent and danger
    public const string Accent = "#2E7D32";
    public const string AccentHover = "#388E3C";
    public const string AccentInk = "#4ADE80";
    public const string Danger = "#C62828";
    public const string DangerHover = "#D32F2F";
    public const string DangerInk = "#F87171";

    private static readonly Dictionary<string, IBrush> Cache = new();
    private static readonly object CacheLock = new();

    public static IBrush Brush(string hex, double opacity = 1.0)
    {
        string key = opacity >= 1.0 ? hex : $"{hex}@{opacity:0.###}";
        lock (CacheLock)
        {
            if (!Cache.TryGetValue(key, out var brush))
            {
                brush = new ImmutableSolidColorBrush(Color.Parse(hex), opacity);
                Cache[key] = brush;
            }
            return brush;
        }
    }

    /// <summary>
    /// Button kinds: primary, secondary, danger, ghost, danger-ghost.
    /// Use <c>button.Classes.Add("primary")</c> or <see cref="Btn"/>.
    /// </summary>
    public static Styles Create()
    {
        var styles = new Styles();
        AddButtonKind(styles, "primary", Accent, AccentHover, "#FFFFFF");
        AddButtonKind(styles, "secondary", "#323237", "#3E3E45", Ink);
        AddButtonKind(styles, "danger", Danger, DangerHover, "#FFFFFF");
        AddButtonKind(styles, "ghost", "#00000000", "#2C2C31", Muted);
        AddButtonKind(styles, "danger-ghost", "#00000000", "#3A2226", DangerInk);

        // Tabs: no background change, only the text brightens. The active tab swaps to tab-active.
        AddButtonKind(styles, "tab", "#00000000", "#00000000", Muted, Ink);
        AddButtonKind(styles, "tab-active", "#00000000", "#00000000", Ink, Ink, Accent);

        AddNoSelectionHighlight(styles);
        return styles;
    }

    /// <summary>
    /// Fluent paints list items with a selection / hover tint. The app draws its own selected
    /// card state, so neutralise the built-in highlight for every list item state.
    /// </summary>
    private static void AddNoSelectionHighlight(Styles styles)
    {
        var states = new[]
        {
            Array.Empty<string>(),
            new[] { ":pointerover" },
            new[] { ":pressed" },
            new[] { ":selected" },
            new[] { ":selected", ":pointerover" },
            new[] { ":selected", ":pressed" },
            new[] { ":selected", ":focus" },
            new[] { ":selected", ":focus-visible" }
        };

        foreach (var combo in states)
        {
            var style = new Style(x =>
            {
                var sel = x.OfType<ListBoxItem>();
                foreach (var state in combo) sel = sel.Class(state);
                return sel.Template().OfType<ContentPresenter>().Name("PART_ContentPresenter");
            });
            style.Setters.Add(new Setter(ContentPresenter.BackgroundProperty, Brushes.Transparent));
            style.Setters.Add(new Setter(ContentPresenter.BorderBrushProperty, Brushes.Transparent));
            styles.Add(style);
        }
    }

    private static void AddButtonKind(
        Styles styles, string kind, string normal, string hover, string foreground, string? hoverForeground = null,
        string? borderHex = null)
    {
        hoverForeground ??= foreground;
        var rest = new Style(x => x.OfType<Button>().Class(kind));
        rest.Setters.Add(new Setter(TemplatedControl.BackgroundProperty, Brush(normal)));
        rest.Setters.Add(new Setter(TemplatedControl.ForegroundProperty, Brush(foreground)));
        rest.Setters.Add(new Setter(InputElement.CursorProperty, new Cursor(StandardCursorType.Hand)));
        styles.Add(rest);

        foreach (var state in new[] { ":pointerover", ":pressed" })
        {
            var over = new Style(x => x.OfType<Button>().Class(kind).Class(state)
                .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"));
            over.Setters.Add(new Setter(ContentPresenter.BackgroundProperty, Brush(hover)));
            over.Setters.Add(new Setter(ContentPresenter.BorderBrushProperty,
                borderHex is null ? Brushes.Transparent : Brush(borderHex)));
            over.Setters.Add(new Setter(ContentPresenter.ForegroundProperty, Brush(hoverForeground)));
            styles.Add(over);
        }
    }

    public static Button Btn(string text, string kind = "secondary", Thickness? padding = null)
    {
        var button = new Button
        {
            Content = text,
            FontSize = 12.5,
            FontWeight = kind is "primary" or "danger" ? FontWeight.Bold : FontWeight.SemiBold,
            CornerRadius = new CornerRadius(6),
            Padding = padding ?? new Thickness(16, 8),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        button.Classes.Add(kind);
        return button;
    }

    /// <summary>Underlined tab button. Call <see cref="SetTabActive"/> to switch state.</summary>
    public static Button Tab(string text, bool active = false)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = text, LetterSpacing = 0.4 },
            FontSize = 12,
            FontWeight = FontWeight.Bold,
            Padding = new Thickness(2, 0, 2, 8),
            BorderThickness = new Thickness(0, 0, 0, 2.5),
            CornerRadius = new CornerRadius(0)
        };
        SetTabActive(button, active);
        return button;
    }

    public static void SetTabActive(Button tab, bool active)
    {
        tab.Classes.Remove("tab");
        tab.Classes.Remove("tab-active");
        tab.Classes.Add(active ? "tab-active" : "tab");
        tab.BorderBrush = active ? Brush(Accent) : Brushes.Transparent;
    }

    public static TextBox Input(string placeholder, string? text = null)
    {
        return new TextBox
        {
            PlaceholderText = placeholder,
            Text = text,
            Background = Brush(Field),
            Foreground = Brush(Ink),
            PlaceholderForeground = Brush(Muted),
            BorderBrush = Brush("#3A3A42"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(11, 9),
            FontSize = 13.5
        };
    }

    public static StackPanel FieldGroup(string label, Control input)
    {
        return new StackPanel
        {
            Spacing = 6,
            Margin = new Thickness(0, 10, 0, 0),
            Children =
            {
                new TextBlock
                {
                    Text = label,
                    FontSize = 12,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = Brush(InkSoft)
                },
                input
            }
        };
    }

    public static StackPanel Heading(string title, string? subtitle = null)
    {
        var stack = new StackPanel { Spacing = 4 };
        stack.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Foreground = Brush(Ink)
        });
        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            stack.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 12.5,
                Foreground = Brush(Muted),
                TextWrapping = TextWrapping.Wrap
            });
        }
        return stack;
    }

    public static StackPanel ButtonRow(params Control[] buttons)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 10,
            Margin = new Thickness(0, 16, 0, 0)
        };
        foreach (var button in buttons) row.Children.Add(button);
        return row;
    }

    /// <summary>Common window setup for small dialogs: fixed width, height fits content.</summary>
    public static void ConfigureDialog(Window window, string title, double width)
    {
        window.Title = title;
        window.Width = width;
        window.SizeToContent = SizeToContent.Height;
        window.CanResize = false;
        window.ShowInTaskbar = false;
        window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        window.Background = Brush(DialogBg);
        window.Styles.Add(Create());
    }
}