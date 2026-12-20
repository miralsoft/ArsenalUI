using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>A key with its modifiers, as a plugin stores a shortcut.</summary>
/// <param name="Key">The key; <see cref="ImGuiKey.None"/> for no shortcut.</param>
/// <param name="Ctrl">Whether Ctrl is held.</param>
/// <param name="Shift">Whether Shift is held.</param>
/// <param name="Alt">Whether Alt is held.</param>
public readonly record struct Hotkey(ImGuiKey Key, bool Ctrl = false, bool Shift = false, bool Alt = false)
{
    /// <summary>No shortcut.</summary>
    public static Hotkey None { get; } = new(ImGuiKey.None);

    /// <summary>True on the frame the shortcut is pressed with exactly its modifiers.</summary>
    public bool IsPressed()
    {
        if (Key == ImGuiKey.None || !ImGui.IsKeyPressed(Key, false))
        {
            return false;
        }

        var io = ImGui.GetIO();
        return io.KeyCtrl == Ctrl && io.KeyShift == Shift && io.KeyAlt == Alt;
    }
}

public sealed partial class ArFrame
{
    private static readonly ImGuiKey[] HotkeyKeys = Enum.GetValues<ImGuiKey>()
        .Where(k => k >= ImGuiKey.Tab && k <= ImGuiKey.KeypadEqual
            && k is not (ImGuiKey.LeftCtrl or ImGuiKey.RightCtrl or ImGuiKey.LeftShift or ImGuiKey.RightShift
                or ImGuiKey.LeftAlt or ImGuiKey.RightAlt or ImGuiKey.LeftSuper or ImGuiKey.RightSuper
                or ImGuiKey.Escape or ImGuiKey.Backspace))
        .ToArray();

    private uint listeningHotkey;

    /// <summary>
    /// A colour field: a swatch with the colour's hex code; a click opens a picker with the theme's
    /// own colours as quick choices.
    /// </summary>
    /// <returns>True on every frame the colour changed.</returns>
    public bool ColorField(string label, ref Vector4 color)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();

        FieldLabel(label);
        var (min, max) = FieldRect();
        var size = max - min;
        ImGui.PushID(label);
        if (Clickable("##field", size))
        {
            ImGui.OpenPopup("##picker");
        }

        var hovered = ImGui.IsItemHovered();
        var open = ImGui.IsPopupOpen("##picker");
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, max, Style.Shape, CornersFor(Style.FieldCorner), Style.Field, open ? Style.Accent.Fill : hovered ? Style.AccentLine : Style.CardLine, Px(Style.LineWidth) * (open ? 2f : 1f));
        var swatch = size.Y - Px(Style.SpaceUnit * 3f);
        var swatchMin = min + new Vector2(Px(Style.SpaceUnit * 1.5f));
        painter.Surface(drawList, swatchMin, swatchMin + new Vector2(swatch * 1.6f, swatch), Style.Shape, CornersFor(Style.BadgeCorner * 0.6f), ImGui.ColorConvertFloat4ToU32(color), Style.Edge, Px(Style.LineWidth));

        Span<char> hex = stackalloc char[9];
        hex[0] = '#';
        var bytes = (ReadOnlySpan<float>)[color.X, color.Y, color.Z, color.W];
        for (var i = 0; i < 4; i++)
        {
            ((byte)Math.Clamp(MathF.Round(bytes[i] * 255f), 0f, 255f)).TryFormat(hex[(1 + (i * 2))..], out _, "X2");
        }

        using (Font(FontRole.Numeric))
        {
            var textHeight = ImGui.GetTextLineHeight();
            SafeText.Draw(drawList, new Vector2(swatchMin.X + (swatch * 1.6f) + Px(Style.SpaceUnit * 3f), min.Y + ((size.Y - textHeight) * 0.5f)), Style.Text, hex);
        }

        var changed = false;
        ImGui.SetNextWindowPos(new Vector2(min.X, max.Y + Px(Style.SpaceUnit)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 3f)));
        if (ImGui.BeginPopup("##picker"))
        {
            ScaleText();
            ImGui.SetNextItemWidth(Px(240f));
            changed |= ImGui.ColorPicker4("##wheel", ref color, ImGuiColorEditFlags.AlphaBar | ImGuiColorEditFlags.NoSidePreview | ImGuiColorEditFlags.DisplayHex);
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
            var quick = (ReadOnlySpan<uint>)[Style.Accent.Fill, Style.House.Fill, Style.Ok.Fill, Style.Wait.Fill, Style.Danger.Fill, Style.Miss.Fill, Style.Text, Style.TextMuted];
            for (var i = 0; i < quick.Length; i++)
            {
                if (i > 0)
                {
                    ImGui.SameLine(0f, Px(Style.SpaceUnit));
                }

                var at = ImGui.GetCursorScreenPos();
                var cell = new Vector2(Px(24f));
                ImGui.PushID(i);
                if (Clickable("##quick", cell))
                {
                    color = ImGui.ColorConvertU32ToFloat4(quick[i]);
                    changed = true;
                }

                var quickHovered = ImGui.IsItemHovered();
                ImGui.PopID();
                painter.Surface(ImGui.GetWindowDrawList(), at, at + cell, Style.Shape, CornersFor(Style.BadgeCorner * 0.6f), quick[i], quickHovered ? Style.Text : Style.Edge, Px(Style.LineWidth));
            }

            ImGui.EndPopup();
        }

        ImGui.PopStyleVar();
        ImGui.PopID();
        EndField(min, max);
        return changed;
    }

    /// <summary>A text field over several lines, for notes and descriptions.</summary>
    /// <param name="label">The label; anything after "##" is identifier only.</param>
    /// <param name="value">The text.</param>
    /// <param name="maxLength">The most characters it accepts.</param>
    /// <param name="lines">How many lines it shows before it scrolls.</param>
    /// <param name="error">A sentence on what is wrong, or null.</param>
    /// <returns>True on every frame the text changed.</returns>
    public bool TextArea(string label, ref string value, int maxLength = 2000, int lines = 4, string? error = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(value);
        ThrowIfClosed();

        FieldLabel(label);
        var min = ImGui.GetCursorScreenPos();
        var width = MathF.Max(Px(120f), ImGui.CalcItemWidth());
        var pad = Px(Style.SpaceUnit * 2.5f);
        var max = min + new Vector2(width, (ImGui.GetTextLineHeight() * Math.Max(1, lines)) + (pad * 2f));
        DrawFieldShape(label, min, max, error is not null);

        ImGui.SetCursorScreenPos(min + new Vector2(pad));
        ImGui.PushStyleColor(ImGuiCol.FrameBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, 0u);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
        ImGui.PushID(label);
        var changed = ImGui.InputTextMultiline("##value", ref value, maxLength, max - min - new Vector2(pad * 2f), ImGuiInputTextFlags.None, (ImGui.ImGuiInputTextCallbackDelegate?)null);
        var active = ImGui.IsItemActive();
        ImGui.PopID();
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor(3);
        var fieldId = ImGui.GetID(label);
        focusedField = active ? fieldId : focusedField == fieldId ? 0 : focusedField;

        EndField(min, max);
        FieldError(error);
        return changed;
    }

    /// <summary>
    /// A field for a keyboard shortcut: click it, press the keys; Escape cancels, Backspace clears.
    /// Shows the shortcut as key caps.
    /// </summary>
    /// <returns>True on the frame the shortcut changed.</returns>
    public bool HotkeyField(string label, ref Hotkey value)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();

        FieldLabel(label);
        var (min, max) = FieldRect();
        var id = ImGui.GetID(label);
        var listening = listeningHotkey == id;
        ImGui.PushID(label);
        if (Clickable("##field", max - min))
        {
            listeningHotkey = listening ? 0 : id;
            listening = !listening;
        }

        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, max, Style.Shape, CornersFor(Style.FieldCorner), Style.Field, listening ? Style.Accent.Fill : hovered ? Style.AccentLine : Style.CardLine, Px(Style.LineWidth) * (listening ? 2f : 1f));

        var changed = false;
        if (listening)
        {
            if (ImGui.IsKeyPressed(ImGuiKey.Escape))
            {
                listeningHotkey = 0;
            }
            else if (ImGui.IsKeyPressed(ImGuiKey.Backspace))
            {
                value = Hotkey.None;
                listeningHotkey = 0;
                changed = true;
            }
            else
            {
                foreach (var key in HotkeyKeys)
                {
                    if (ImGui.IsKeyPressed(key, false))
                    {
                        var io = ImGui.GetIO();
                        value = new Hotkey(key, io.KeyCtrl, io.KeyShift, io.KeyAlt);
                        listeningHotkey = 0;
                        changed = true;
                        break;
                    }
                }
            }
        }

        var inner = min + new Vector2(Px(Style.SpaceUnit * 3f), 0f);
        ImGui.SetCursorScreenPos(new Vector2(inner.X, min.Y + (((max.Y - min.Y) - (ImGui.GetTextLineHeight() + Px(Style.SpaceUnit * 1.5f))) * 0.5f)));
        if (listeningHotkey == id)
        {
            var textHeight = ImGui.GetTextLineHeight();
            SafeText.Draw(drawList, new Vector2(inner.X, min.Y + (((max.Y - min.Y) - textHeight) * 0.5f)), Style.AccentText, host.Texts.HotkeyListen);
        }
        else if (value.Key == ImGuiKey.None)
        {
            var textHeight = ImGui.GetTextLineHeight();
            SafeText.Draw(drawList, new Vector2(inner.X, min.Y + (((max.Y - min.Y) - textHeight) * 0.5f)), Style.TextMuted, host.Texts.HotkeyNone);
        }
        else
        {
            Keys(value);
        }

        EndField(min, max);
        return changed;
    }

    /// <summary>A key cap, for showing a key in text: <c>ar.Kbd("Ctrl")</c>.</summary>
    public void Kbd(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        ThrowIfClosed();
        DrawKeyCap(key);
    }

    /// <summary>A shortcut as key caps joined by plus signs, on one line.</summary>
    public void Keys(Hotkey hotkey)
    {
        ThrowIfClosed();
        var first = true;
        void Cap(string text)
        {
            if (!first)
            {
                ImGui.SameLine(0f, Px(Style.SpaceUnit));
                SafeText.Unformatted("+");
                ImGui.SameLine(0f, Px(Style.SpaceUnit));
            }

            DrawKeyCap(text);
            first = false;
        }

        if (hotkey.Ctrl)
        {
            Cap("Ctrl");
        }

        if (hotkey.Shift)
        {
            Cap("Shift");
        }

        if (hotkey.Alt)
        {
            Cap("Alt");
        }

        if (hotkey.Key != ImGuiKey.None)
        {
            Cap(KeyName(hotkey.Key));
        }
    }

    /// <summary>The current Eorzea time, with a diamond in the house colour: <c>ET 13:42</c>.</summary>
    public void EorzeaClock()
    {
        ThrowIfClosed();
        var time = Core.Time.EorzeaTime.At(DateTimeOffset.UtcNow);
        Span<char> text = stackalloc char[8];
        "ET ".AsSpan().CopyTo(text);
        time.Hour.TryFormat(text[3..], out _, "00");
        text[5] = ':';
        time.Minute.TryFormat(text[6..], out _, "00");
        using (Font(FontRole.Numeric))
        {
            var size = SafeText.Size(text);
            var min = ImGui.GetCursorScreenPos();
            var diamond = size.Y * 0.5f;
            ImGui.Dummy(new Vector2(diamond + Px(Style.SpaceUnit * 2f) + size.X, size.Y));
            var drawList = ImGui.GetWindowDrawList();
            Glyphs.Diamond(drawList, min + new Vector2(0f, (size.Y - diamond) * 0.5f), diamond, Style.House.Fill, filled: true, 1f);
            SafeText.Draw(drawList, min + new Vector2(diamond + Px(Style.SpaceUnit * 2f), 0f), Style.Title, text);
        }

        Tooltip(host.Texts.EorzeaTime);
    }

    /// <summary>
    /// A window of Eorzean hours on a 24-hour strip, for example when a fish bites: drag across the
    /// strip to set it, from the first hour up to the last. The current hour is marked.
    /// </summary>
    /// <param name="label">The label; anything after "##" is identifier only.</param>
    /// <param name="start">The first hour, 0 to 23.</param>
    /// <param name="end">The hour the window ends, 0 to 23; equal to start for the whole day.</param>
    /// <returns>True on every frame the window changed.</returns>
    public bool EorzeaWindow(string label, ref int start, ref int end)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();

        FieldLabel(label);
        var width = MathF.Max(Px(240f), ImGui.CalcItemWidth());
        var cellHeight = Px(Style.FieldHeight) * 0.75f;
        var min = ImGui.GetCursorScreenPos();
        var cell = width / 24f;
        ImGui.PushID(label);
        ImGui.InvisibleButton("##strip", new Vector2(width, cellHeight));
        var active = ImGui.IsItemActive();
        var id = ImGui.GetID("##strip");
        ImGui.PopID();

        var changed = false;
        var hour = Math.Clamp((int)((ImGui.GetIO().MousePos.X - min.X) / cell), 0, 23);
        if (ImGui.IsItemActivated())
        {
            start = hour;
            end = (hour + 1) % 24;
            changed = true;
            dragAnchor = id;
        }
        else if (active && dragAnchor == id)
        {
            var newEnd = (hour + 1) % 24;
            if (newEnd != end && hour != ((start + 23) % 24))
            {
                end = newEnd;
                changed = true;
            }
        }

        var now = Core.Time.EorzeaTime.At(DateTimeOffset.UtcNow);
        var drawList = ImGui.GetWindowDrawList();
        for (var h = 0; h < 24; h++)
        {
            var cellMin = new Vector2(min.X + (h * cell), min.Y);
            var inside = Core.Time.EorzeaTime.InWindow(h, start, end);
            drawList.AddRectFilled(cellMin + new Vector2(1f, 0f), cellMin + new Vector2(cell - 1f, cellHeight), inside ? Style.AccentSoft : Style.Field);
            if (inside)
            {
                drawList.AddRectFilled(cellMin + new Vector2(1f, cellHeight - Px(3f)), cellMin + new Vector2(cell - 1f, cellHeight), Style.Accent.Fill);
            }
        }

        var nowX = min.X + (now.DayShare * width);
        drawList.AddLine(new Vector2(nowX, min.Y - Px(3f)), new Vector2(nowX, min.Y + cellHeight + Px(3f)), Style.House.Fill, Px(2f));

        using (Font(FontRole.Small))
        {
            Span<char> digits = stackalloc char[2];
            for (var h = 0; h <= 24; h += 6)
            {
                (h % 24).TryFormat(digits, out var written, "00");
                var x = MathF.Min(min.X + (h * cell), min.X + width - SafeText.Size(digits[..written]).X);
                SafeText.Draw(drawList, new Vector2(x, min.Y + cellHeight + Px(2f)), Style.TextMuted, digits[..written]);
            }

            ImGui.Dummy(new Vector2(width, ImGui.GetTextLineHeight() + Px(2f)));
        }

        return changed;
    }

    private uint dragAnchor;

    private void DrawKeyCap(string text)
    {
        using var font = Font(FontRole.Small);
        var size = SafeText.Size(text);
        var pad = new Vector2(Px(Style.SpaceUnit * 2f), Px(Style.SpaceUnit));
        var min = ImGui.GetCursorScreenPos();
        var capSize = size + (pad * 2f) + new Vector2(0f, Px(2f));
        ImGui.Dummy(capSize);
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + capSize, Style.Shape, CornersFor(Style.BadgeCorner * 0.6f), Style.Popup, Style.Edge, Px(Style.LineWidth));
        drawList.AddLine(new Vector2(min.X + Px(2f), min.Y + capSize.Y - Px(1f)), new Vector2(min.X + capSize.X - Px(2f), min.Y + capSize.Y - Px(1f)), Style.Edge, Px(2f));
        SafeText.Draw(drawList, min + pad, Style.Text, text);
    }

    private static string KeyName(ImGuiKey key) => key switch
    {
        >= ImGuiKey.Key0 and <= ImGuiKey.Key9 => ((char)('0' + (key - ImGuiKey.Key0))).ToString(),
        _ => key.ToString(),
    };
}
