using System.Globalization;
using System.Numerics;
using System.Text;
using ArsenalUI.Core.Text;
using ArsenalUI.Core.Time;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using ArsenalUI.Drawing;

namespace ArsenalUI;

/// <summary>An Eorzean alarm of <see cref="ArFrame.AlarmList"/>; the list changes it in place.</summary>
public sealed class Alarm
{
    /// <summary>An alarm for <paramref name="name"/> at <paramref name="hour"/>:<paramref name="minute"/> Eorzea time.</summary>
    public Alarm(string name, int hour, int minute = 0, uint? iconId = null)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Hour = hour;
        Minute = minute;
        IconId = iconId;
    }

    /// <summary>What it is for, for example a fish.</summary>
    public string Name { get; set; }

    /// <summary>The icon, or null.</summary>
    public uint? IconId { get; set; }

    /// <summary>The Eorzean hour.</summary>
    public int Hour { get; set; }

    /// <summary>The Eorzean minute.</summary>
    public int Minute { get; set; }

    /// <summary>Whether it is on.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Whether it plays a sound.</summary>
    public bool Sound { get; set; } = true;
}

/// <summary>A FATE for <see cref="ArFrame.FateCard"/>.</summary>
/// <param name="Name">The name.</param>
/// <param name="IconId">The FATE's icon, or null.</param>
/// <param name="Level">Its level.</param>
/// <param name="Progress">How far it is, 0 to 1.</param>
public sealed record FateInfo(string Name, uint? IconId, int Level, float Progress)
{
    /// <summary>When it ends, or null when unknown.</summary>
    public DateTimeOffset? Ends { get; init; }

    /// <summary>Whether it carries the bonus.</summary>
    public bool Bonus { get; init; }

    /// <summary>The distance in yalms, or null.</summary>
    public float? Distance { get; init; }
}

public sealed partial class ArFrame
{
    private readonly StringBuilder diagnosticsText = new();
    private double diagnosticsBuilt = -10.0;
    private (string Key, string Value)[] diagnosticsRows = [];

    /// <summary>
    /// Eorzean alarms in rows: a switch, the icon and name, the Eorzea time, when it next comes in
    /// real time (in the house colour under a minute), a bell for the sound and a cross to remove it.
    /// </summary>
    /// <returns>True on the frame an alarm was changed or removed.</returns>
    public bool AlarmList(string id, IList<Alarm> alarms)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(alarms);
        ThrowIfClosed();
        var changed = false;
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var rowHeight = MathF.Max(Px(Style.SwitchHeight), lineHeight) + Px(Style.SpaceUnit * 3f);
        var drawList = ImGui.GetWindowDrawList();
        var now = DateTimeOffset.Now;
        Span<char> text = stackalloc char[16];
        ImGui.PushID(id);
        var remove = -1;
        for (var i = 0; i < alarms.Count; i++)
        {
            var alarm = alarms[i];
            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(i);

            // The switch, centred in the row.
            ImGui.SetCursorScreenPos(min + new Vector2(0f, (rowHeight - Px(Style.SwitchHeight)) * 0.5f));
            var enabled = alarm.Enabled;
            if (Switch("##on", ref enabled))
            {
                alarm.Enabled = enabled;
                changed = true;
            }

            var x = min.X + Px(Style.SwitchWidth) + Px(Style.SpaceUnit * 3f);
            var textY = min.Y + ((rowHeight - lineHeight) * 0.5f);
            if (alarm.IconId is { } icon)
            {
                DrawGameIcon(drawList, icon, new Vector2(x, textY), lineHeight, null, alarm.Enabled ? 0xFFFFFFFFu : 0x60FFFFFFu);
                x += lineHeight + Px(Style.SpaceUnit * 2f);
            }

            SafeText.Draw(drawList, new Vector2(x, textY), alarm.Enabled ? Style.Text : Style.TextMuted, alarm.Name);

            // From the right: remove, sound, next time, Eorzea time.
            var right = min.X + width;
            var button = rowHeight - Px(Style.SpaceUnit * 2f);
            ImGui.SetCursorScreenPos(new Vector2(right - button, min.Y + Px(Style.SpaceUnit)));
            if (RowIcon("##remove", FontAwesomeIcon.Times, button, Style.TextMuted))
            {
                remove = i;
            }

            right -= button + Px(Style.SpaceUnit);
            ImGui.SetCursorScreenPos(new Vector2(right - button, min.Y + Px(Style.SpaceUnit)));
            if (RowIcon("##sound", alarm.Sound ? FontAwesomeIcon.Bell : FontAwesomeIcon.BellSlash, button, alarm.Sound ? Style.HouseText : Style.TextFaint))
            {
                alarm.Sound = !alarm.Sound;
                changed = true;
            }

            right -= button + Px(Style.Gap);
            using (Font(FontRole.Numeric))
            {
                var until = EorzeaTime.UntilHour(now, alarm.Hour) + TimeSpan.FromSeconds(alarm.Minute * EorzeaTime.RealSecondsPerHour / 60.0);
                if (until.TotalSeconds > 24 * EorzeaTime.RealSecondsPerHour)
                {
                    until -= TimeSpan.FromSeconds(24 * EorzeaTime.RealSecondsPerHour);
                }

                var written = Durations.Format(until, text);
                var size = SafeText.Size(text[..written]);
                var soon = alarm.Enabled && until.TotalSeconds < 60;
                SafeText.Draw(drawList, new Vector2(right - size.X, textY), soon ? Style.HouseText : alarm.Enabled ? Style.TextSecondary : Style.TextFaint, text[..written]);
                right -= size.X + Px(Style.Gap);

                text[0] = 'E';
                text[1] = 'T';
                text[2] = ' ';
                Two(text, 3, alarm.Hour);
                text[5] = ':';
                Two(text, 6, alarm.Minute);
                size = SafeText.Size(text[..8]);
                SafeText.Draw(drawList, new Vector2(right - size.X, textY), alarm.Enabled ? Style.Title : Style.TextMuted, text[..8]);
            }

            drawList.AddLine(new Vector2(min.X, min.Y + rowHeight), new Vector2(min.X + width, min.Y + rowHeight), Style.Rule, Px(1f));
            ImGui.PopID();
            ImGui.SetCursorScreenPos(min);
            ImGui.Dummy(new Vector2(width, rowHeight));
        }

        if (remove >= 0)
        {
            alarms.RemoveAt(remove);
            changed = true;
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// What a bug report needs: plugin and library versions, theme, language, scale, motion and
    /// font problems, plus the plugin's own lines and the last errors of its log; a button copies
    /// it all as text.
    /// </summary>
    public void DiagnosticsPanel(IReadOnlyList<(string Key, string Value)>? extra = null, LogBuffer? errors = null)
    {
        ThrowIfClosed();

        // Rebuilt once a second, not every frame: the values change rarely.
        if (Now - diagnosticsBuilt > 1.0)
        {
            diagnosticsBuilt = Now;
            var rows = new List<(string, string)>
            {
                ("Plugin", $"{host.PluginId} {host.PluginVersion}"),
                ("ArsenalUI", typeof(ArsenalUi).Assembly.GetName().Version?.ToString() ?? "?"),
                ("Theme", host.Selection.ThemeId ?? "default"),
                ("Language", host.Language),
                ("Scale", Scale.ToString("0.00", CultureInfo.InvariantCulture)),
                ("Reduced motion", ReducedMotion ? "yes" : "no"),
                ("Font problems", host.FontLoadErrors.Count().ToString(CultureInfo.InvariantCulture)),
            };
            if (extra is not null)
            {
                rows.AddRange(extra);
            }

            diagnosticsRows = [.. rows];
        }

        foreach (var (key, value) in diagnosticsRows)
        {
            KeyValue(key, value);
        }

        var lastErrors = 0;
        if (errors is not null)
        {
            for (var i = errors.Count - 1; i >= 0 && lastErrors < 5; i--)
            {
                if (errors[i].Level == LogLevel.Error)
                {
                    lastErrors++;
                    Paragraph(errors[i].Text, Style.Danger.Text);
                }
            }
        }

        if (Button(host.Texts.CopyDiagnostics, ButtonKind.Tonal))
        {
            diagnosticsText.Clear();
            foreach (var (key, value) in diagnosticsRows)
            {
                diagnosticsText.Append(key).Append(": ").Append(value).Append('\n');
            }

            if (errors is not null)
            {
                for (var i = 0; i < errors.Count; i++)
                {
                    if (errors[i].Level >= LogLevel.Warning)
                    {
                        diagnosticsText.Append(errors[i].At.ToString("u", CultureInfo.InvariantCulture)).Append(' ').Append(errors[i].Level).Append(": ").Append(errors[i].Text).Append('\n');
                    }
                }
            }

            ImGui.SetClipboardText(diagnosticsText.ToString());
            if (currentWindow is not null)
            {
                currentWindow.ShowToast(host.Texts.Copied, ToastKind.Success);
            }
        }
    }

    /// <summary>
    /// A FATE as a row: its progress as a ring with the share inside, the icon, name and level, the
    /// time left, a star for the bonus and the distance.
    /// </summary>
    /// <returns>True on the frame it was clicked.</returns>
    public bool FateCard(string id, FateInfo fate)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(fate);
        ThrowIfClosed();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var ring = (lineHeight * 2f) + Px(Style.SpaceUnit * 2f);
        var pad = Px(Style.SpaceUnit * 2f);
        var height = ring + (pad * 2f);
        var min = ImGui.GetCursorScreenPos();
        var clicked = Clickable(id, new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner), hovered ? Style.Card : Style.Field, fate.Bonus ? Style.House.Fill : Style.CardLine, Px(fate.Bonus ? 1.5f : 1f));

        // The progress ring.
        var progress = Math.Clamp(fate.Progress, 0f, 1f);
        var center = min + new Vector2(pad + (ring * 0.5f), height * 0.5f);
        var radius = (ring * 0.5f) - Px(3f);
        drawList.AddCircle(center, radius, Style.Edge, 32, Px(4f));
        if (progress > 0f)
        {
            drawList.PathClear();
            drawList.PathArcTo(center, radius, -MathF.PI / 2f, (-MathF.PI / 2f) + (progress * MathF.Tau), 32);
            drawList.PathStroke(progress >= 1f ? Style.Ok.Text : Style.Accent.Fill, ImDrawFlags.None, Px(4f));
        }

        Span<char> text = stackalloc char[24];
        using (Font(FontRole.Numeric))
        {
            ((int)MathF.Round(progress * 100f)).TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
            text[written++] = '%';
            var size = SafeText.Size(text[..written]);
            SafeText.Draw(drawList, center - (size * 0.5f), Style.Title, text[..written]);
        }

        var x = min.X + pad + ring + Px(Style.SpaceUnit * 3f);
        var top = min.Y + pad + Px(2f);
        if (fate.IconId is { } icon)
        {
            DrawGameIcon(drawList, icon, new Vector2(x, top), lineHeight, null);
            x += lineHeight + Px(Style.SpaceUnit * 2f);
        }

        SafeText.Draw(drawList, new Vector2(x, top), Style.Title, fate.Name);
        using (Font(FontRole.Small))
        {
            var written = Compose(text, host.Texts.LevelShort, fate.Level);
            SafeText.Draw(drawList, new Vector2(min.X + pad + ring + Px(Style.SpaceUnit * 3f), top + lineHeight + Px(4f)), Style.TextMuted, text[..written]);
        }

        // From the right: the time left on the first line, bonus and distance on the second.
        var right = min.X + width - pad;
        if (fate.Ends is { } ends)
        {
            using var font = Font(FontRole.Numeric);
            var written = Durations.Format(ends - DateTimeOffset.Now, text);
            var size = SafeText.Size(text[..written]);
            var urgent = (ends - DateTimeOffset.Now).TotalMinutes < 3;
            SafeText.Draw(drawList, new Vector2(right - size.X, top), urgent ? Style.Danger.Text : Style.TextSecondary, text[..written]);
        }

        var secondY = top + lineHeight + Px(4f);
        if (fate.Distance is { } distance)
        {
            using var font = Font(FontRole.Small);
            ((int)MathF.Round(distance)).TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
            text[written++] = ' ';
            text[written++] = 'y';
            var size = SafeText.Size(text[..written]);
            SafeText.Draw(drawList, new Vector2(right - size.X, secondY), Style.TextMuted, text[..written]);
            right -= size.X + Px(Style.SpaceUnit * 3f);
        }

        if (fate.Bonus)
        {
            DrawIcon(drawList, FontAwesomeIcon.Star, new Vector2(right - (lineHeight * 0.5f), secondY + (lineHeight * 0.45f)), Style.HouseText);
            if (hovered)
            {
                ShowTooltip(host.Texts.FateBonus);
            }
        }

        return clicked;
    }

    /// <summary>
    /// A weather change as a chip: the weather before, an arrow, the weather after; outlined in the
    /// house colour while <paramref name="active"/>, the names on hover.
    /// </summary>
    public void WeatherChange(uint fromIcon, string fromName, uint toIcon, string toName, bool active = false)
    {
        ArgumentNullException.ThrowIfNull(fromName);
        ArgumentNullException.ThrowIfNull(toName);
        ThrowIfClosed();
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight + Px(4f);
        var arrow = lineHeight;
        var size = new Vector2(Px(6f) + icon + arrow + icon + Px(6f), icon + Px(6f));
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner), active ? Style.HouseSoft : Style.Field, active ? Style.House.Fill : Style.Edge, Px(active ? 1.5f : 1f));
        var y = min.Y + Px(3f);
        DrawGameIcon(drawList, fromIcon, new Vector2(min.X + Px(6f), y), icon, null);
        var c = new Vector2(min.X + Px(6f) + icon + (arrow * 0.5f), min.Y + (size.Y * 0.5f));
        var s = arrow * 0.22f;
        var ink = active ? Style.HouseText : Style.TextMuted;
        drawList.AddLine(c - new Vector2(s * 1.4f, 0f), c + new Vector2(s * 1.4f, 0f), ink, Px(1.5f));
        drawList.AddLine(c + new Vector2(s * 0.4f, -s), c + new Vector2(s * 1.4f, 0f), ink, Px(1.5f));
        drawList.AddLine(c + new Vector2(s * 0.4f, s), c + new Vector2(s * 1.4f, 0f), ink, Px(1.5f));
        DrawGameIcon(drawList, toIcon, new Vector2(min.X + Px(6f) + icon + arrow, y), icon, null);
        if (hovered)
        {
            BeginThemedTooltip(360f);
            SafeText.Unformatted(fromName);
            ImGui.SameLine();
            SafeText.Colored(ImGui.ColorConvertU32ToFloat4(Style.TextMuted), "->");
            ImGui.SameLine();
            SafeText.Unformatted(toName);
            EndThemedTooltip();
        }
    }

    private bool RowIcon(string id, FontAwesomeIcon icon, float side, uint ink)
    {
        var at = ImGui.GetCursorScreenPos();
        var clicked = Clickable(id, new Vector2(side));
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        if (hovered)
        {
            painter.Fill(drawList, at, at + new Vector2(side), Style.Shape, CornersFor(Style.BadgeCorner), 0f, Style.Card);
        }

        DrawIcon(drawList, icon, at + new Vector2(side * 0.5f), hovered ? Style.Text : ink);
        return clicked;
    }
}
