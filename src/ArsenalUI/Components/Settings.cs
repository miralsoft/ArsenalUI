using System.Numerics;
using ArsenalUI.Core.Localization;
using ArsenalUI.Core.Notes;
using Dalamud.Bindings.ImGui;
using ArsenalUI.Drawing;

namespace ArsenalUI;

/// <summary>Closes a setting row at the end of its <c>using</c> block.</summary>
public readonly struct SettingRowScope : IDisposable
{
    private readonly ArFrame? frame;

    internal SettingRowScope(ArFrame frame) => this.frame = frame;

    /// <inheritdoc />
    public void Dispose() => frame?.EndSettingRow();
}

public sealed partial class ArFrame
{
    private Vector2 settingMin;
    private float settingWidth;
    private float settingTextBottom;
    private bool settingOpen;
    private bool settingHidden;
    private LineState settingLine;
    private Drawing.ScopeMark settingMark;

    /// <summary>
    /// A row of a settings page: what the setting is and what it does on the left, its control on
    /// the right, a rule beneath. Draw the control inside the <c>using</c> block.
    /// </summary>
    /// <param name="label">The setting's name.</param>
    /// <param name="description">One sentence on what it changes, or null.</param>
    /// <example><code>using (ar.SettingRow("Show caught fish", "Lists fish already in your log.")) { ar.Switch("##caught", ref showCaught); }</code></example>
    public SettingRowScope SettingRow(string label, string? description = null) => SettingRow(label, description, null);

    /// <summary>
    /// A setting row with a help marker directly after its name, so the control column stays clean
    /// at the right edge. Inside <see cref="DependsOn(bool, string?)"/> the name is indented under
    /// its parent while the control and the rule stay in the parent's column.
    /// </summary>
    /// <param name="label">The setting's name.</param>
    /// <param name="description">One sentence on what it changes, or null.</param>
    /// <param name="help">A longer explanation behind a "?" after the name, or null.</param>
    public SettingRowScope SettingRow(string label, string? description, string? help) => SettingRow(label, description, help, wideControl: false);

    /// <summary>
    /// A setting row whose control may take the row: with <paramref name="wideControl"/> the name
    /// column is as wide as the name, and the control, for example a text field with a long value,
    /// starts right after it and reaches to the row's end instead of standing far right.
    /// </summary>
    /// <param name="label">The setting's name.</param>
    /// <param name="description">One sentence on what it changes, or null.</param>
    /// <param name="help">A longer explanation behind a "?" after the name, or null.</param>
    /// <param name="wideControl">Whether the control starts right after the name.</param>
    public SettingRowScope SettingRow(string label, string? description, string? help, bool wideControl)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        if (settingOpen)
        {
            throw new InvalidOperationException("Setting rows do not nest.");
        }

        settingLine = LineState.Here();

        // A row is never the neighbour a heading or a label before it takes its height from.
        EndShortLine();
        settingOpen = true;
        settingWindow = WindowId();

        // A child row starts in its parent's column; only its name is indented.
        var indent = dependentIndent;
        settingMin = ImGui.GetCursorScreenPos() - new Vector2(indent, 0f);
        settingHidden = !SettingMatches(label, description);
        if (settingHidden)
        {
            // Left out by the settings search: laid out under an empty clip, so nothing shows or
            // takes the pointer, and the space is given back when the row ends.
            ImGui.PushClipRect(settingMin, settingMin, false);
        }
        else
        {
            settingsShown++;
        }

        // Measured at the parent's column, so a child row keeps its control and its rule there.
        ImGui.SetCursorScreenPos(settingMin);
        settingWidth = ImGui.CalcItemWidth();
        if (settingWidth < Px(120f))
        {
            // An item width left tiny by what came before (seen in a hidden card while searching):
            // the room the row has instead, so the row lays out as it would without the search.
            settingWidth = MathF.Max(settingWidth, AvailableWidth());
        }

        var pad = Px(Style.SpaceUnit * 3f);
        var textWidth = settingWidth * 0.58f;
        if (wideControl)
        {
            var name = SafeText.Size(Drawing.Label.Visible(label)).X + indent;
            if (help is not null)
            {
                name += Px(Style.SpaceUnit * 2f) + ImGui.GetTextLineHeight();
            }

            // Never a minimum above the maximum, whatever the width: Math.Clamp would throw.
            textWidth = Math.Clamp(name, MathF.Min(Px(120f), textWidth), textWidth);
        }

        var controlLeft = settingMin.X + textWidth + Px(Style.Gap);

        // A name alone sits on the control's centre line; with a description the two stand as a block.
        var centre = description is null ? MathF.Max(0f, (ControlHeight - ImGui.GetTextLineHeight()) * 0.5f) : 0f;
        ImGui.SetCursorScreenPos(settingMin + new Vector2(indent, pad + centre));
        // The name wraps short of its "?", so the marker after its last line stays in the name
        // column and the control never covers it.
        var columnEnd = ImGui.GetCursorPosX() + textWidth - indent;
        var marker = help is null ? 0f : Px(Style.SpaceUnit * 2f) + ImGui.GetTextLineHeight();
        ImGui.PushTextWrapPos(MathF.Max(ImGui.GetCursorPosX() + Px(40f), columnEnd - marker));
        SafeText.Unformatted(Drawing.Label.Visible(label));
        ImGui.PopTextWrapPos();
        ImGui.PushTextWrapPos(columnEnd);
        if (help is not null)
        {
            ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
            HelpMarker(help);
        }

        if (description is not null)
        {
            using (Font(FontRole.Small))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, Style.TextMuted);
                SafeText.Unformatted(description);
                ImGui.PopStyleColor();
            }
        }

        ImGui.PopTextWrapPos();
        settingTextBottom = ImGui.GetCursorScreenPos().Y;

        ImGui.SetCursorScreenPos(new Vector2(controlLeft, settingMin.Y + pad));
        settingMark = Drawing.ScopeMark.Here();
        ImGui.BeginGroup();
        // A row with an action keeps room for it at the right, measured when it was drawn last frame,
        // so the control before it ends short of it instead of pushing it past the edge.
        settingKey = ImGui.GetID(label);
        var reserved = settingActions.GetValueOrDefault(settingKey);
        ImGui.PushItemWidth(MathF.Max(Px(60f), settingMin.X + settingWidth - controlLeft - reserved));
        return new SettingRowScope(this);
    }

    /// <summary>
    /// An action that belongs to the setting of the open row, for example "Test" next to a sound
    /// choice, drawn on the row beside its control rather than below the rule.
    /// </summary>
    /// <param name="label">The action.</param>
    /// <param name="kind">Its look.</param>
    /// <param name="enabled">Whether it can be clicked; off, it looks as a disabled <see cref="Button(string, ButtonKind, bool)"/> does.</param>
    /// <returns>True on the frame it is clicked.</returns>
    public bool SettingAction(string label, ButtonKind kind = ButtonKind.Tonal, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        if (!settingOpen)
        {
            return Button(label, kind, enabled);
        }

        // The toolbar's group gap, so the action stands apart from the control it belongs to.
        var gap = Px(Style.SpaceSection);
        ImGui.SameLine(0f, gap);
        var clicked = Button(label, kind, enabled);
        settingActions[settingKey] = ImGui.GetItemRectSize().X + gap;
        return clicked;
    }

    // The room each row's action took last frame, by the row's id; the id of the open row.
    private readonly Dictionary<uint, float> settingActions = [];
    private uint settingKey;

    /// <summary>
    /// A text setting: a setting row whose control is a text field, the name on the left like every
    /// other row, an optional hint in the empty field.
    /// </summary>
    /// <returns>True on the frame the text changed.</returns>
    public bool SettingTextField(string label, string? description, ref string value, string? hint = null, int maxLength = 256)
    {
        ArgumentNullException.ThrowIfNull(label);
        using (SettingRow(label, description, null, wideControl: true))
        {
            ImGui.PushID(label);
            var changed = TextField("##value", ref value, maxLength, hint);
            ImGui.PopID();
            return changed;
        }
    }

    internal void LeaveDependent(float indent) => dependentIndent = MathF.Max(0f, dependentIndent - indent);

    private float dependentIndent;

    internal void EndSettingRow()
    {
        if (!settingOpen)
        {
            return;
        }

        settingOpen = false;
        if (!settingMark.Return())
        {
            settingHidden = false;
            return;
        }

        ImGui.PopItemWidth();
        ImGui.EndGroup();
        if (settingHidden)
        {
            ImGui.PopClipRect();
            settingLine.Restore();
            settingHidden = false;
            TakeBackSameLine();
            return;
        }

        var bottom = MathF.Max(settingTextBottom, ImGui.GetItemRectMax().Y) + Px(Style.SpaceUnit * 3f);
        var line = Px(Style.LineWidth);
        ImGui.GetWindowDrawList().AddLine(new Vector2(settingMin.X, bottom), new Vector2(settingMin.X + settingWidth, bottom), Style.Rule, line);
        ImGui.SetCursorScreenPos(settingMin);
        ImGui.Dummy(new Vector2(settingWidth, bottom + line - settingMin.Y));
    }

    /// <summary>
    /// The language choice every plugin offers (blueprint section 6): "follow Dalamud" or one of the
    /// languages the library ships. Pass the same setting to <see cref="ArsenalUi.SetLanguage"/>.
    /// </summary>
    /// <param name="label">The identifier; not shown, the row's label says what it is.</param>
    /// <param name="setting">The setting: "auto" or a language code.</param>
    /// <returns>True on the frame it changed.</returns>
    public bool LanguageSetting(string label, ref string setting)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(setting);
        ThrowIfClosed();

        var index = 0;
        for (var i = 0; i < TextCatalog.Languages.Count; i++)
        {
            if (string.Equals(TextCatalog.Languages[i], setting, StringComparison.OrdinalIgnoreCase))
            {
                index = i + 1;
            }
        }

        if (!Combo(label, ref index, host.Texts.LanguageChoices))
        {
            return false;
        }

        setting = index == 0 ? LanguageResolver.Automatic : TextCatalog.Languages[index - 1];
        return true;
    }

    /// <summary>A small marker in the house colour saying "new", for entries the player has not seen.</summary>
    public void NewBadge()
    {
        ThrowIfClosed();
        using var font = Font(FontRole.Small);
        var text = host.Texts.New;
        Span<char> upper = stackalloc char[Math.Min(text.Length, MaxStackText)];
        text.AsSpan(0, upper.Length).ToUpperInvariant(upper);
        var textSize = SafeText.Size(upper);
        var pad = new Vector2(Px(Style.SpaceUnit * 1.5f), Px(Style.SpaceUnit * 0.5f));
        var min = ImGui.GetCursorScreenPos();
        var size = textSize + (pad * 2f);
        ImGui.Dummy(size);
        var drawList = ImGui.GetWindowDrawList();
        painter.Fill(drawList, min, min + size, Style.Shape, CornersFor(Style.BadgeCorner * 0.6f), 0f, Style.House.Fill);
        SafeText.Draw(drawList, min + pad, Style.House.Text, upper);
    }

    /// <summary>
    /// The "What's new" view (blueprint section 5): one card per version, newest first, versions
    /// newer than <paramref name="lastSeen"/> marked new. The plugin stores the newest version
    /// shown once the player has seen it.
    /// </summary>
    /// <param name="notes">The release notes, in any order the plugin keeps them; drawn as given.</param>
    /// <param name="lastSeen">The newest version the player has seen, or null.</param>
    public void WhatsNew(IReadOnlyList<ReleaseNote> notes, string? lastSeen)
    {
        ArgumentNullException.ThrowIfNull(notes);
        ThrowIfClosed();
        if (notes.Count == 0)
        {
            Paragraph(host.Texts.WhatsNewEmpty);
            return;
        }

        for (var i = 0; i < notes.Count; i++)
        {
            var note = notes[i];
            if (i > 0)
            {
                Gap();
            }

            using (Card(note.Version, emphasis: i == 0))
            {
                Caption(note.Date);
                if (ReleaseNote.IsNewer(note.Version, lastSeen))
                {
                    ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
                    NewBadge();
                }

                NoteBody(note, leading: true);
            }
        }
    }

    /// <summary>
    /// The "What's new" view with the older versions folded: the newest
    /// <paramref name="openNewest"/> versions, and every version newer than
    /// <paramref name="lastSeen"/>, stand open as cards; each older one is a row with its version and
    /// date that opens to its notes, which then do not repeat version and date.
    /// </summary>
    /// <param name="notes">The release notes, newest first.</param>
    /// <param name="lastSeen">The newest version the player has seen, or null.</param>
    /// <param name="openNewest">How many of the newest versions stand open; at least one.</param>
    public void WhatsNew(IReadOnlyList<ReleaseNote> notes, string? lastSeen, int openNewest)
    {
        ArgumentNullException.ThrowIfNull(notes);
        ThrowIfClosed();
        if (notes.Count == 0)
        {
            Paragraph(host.Texts.WhatsNewEmpty);
            return;
        }

        for (var i = 0; i < notes.Count; i++)
        {
            var note = notes[i];
            var unseen = ReleaseNote.IsNewer(note.Version, lastSeen);
            if (i < Math.Max(1, openNewest) || unseen)
            {
                if (i > 0)
                {
                    Gap();
                }

                using (Card(note.Version, emphasis: i == 0))
                {
                    Caption(note.Date);
                    if (unseen)
                    {
                        ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
                        NewBadge();
                    }

                    NoteBody(note, leading: true);
                }

                continue;
            }

            if (Section(FoldedNoteTitle(note), defaultOpen: false))
            {
                using (Card())
                {
                    NoteBody(note, leading: false);
                }
            }
        }
    }

    // The heading of a folded note, "1.3.0 · 29.11.2026", made once per note, not per frame.
    private readonly Dictionary<ReleaseNote, string> foldedNoteTitles = new(ReferenceEqualityComparer.Instance);

    private string FoldedNoteTitle(ReleaseNote note)
    {
        if (!foldedNoteTitles.TryGetValue(note, out var title))
        {
            title = note.Date.Length > 0 ? note.Version + " \u00b7 " + note.Date : note.Version;
            foldedNoteTitles[note] = title;
        }

        return title;
    }

    /// <summary>
    /// The body of a release note: its summary, its items and its grouped sections. Without
    /// <paramref name="leading"/> (a card with no heading, its version and date on the row that
    /// opened it) it starts with its first part, with no space above it.
    /// </summary>
    private void NoteBody(ReleaseNote note, bool leading)
    {
        var spaced = leading;
        if (note.Summary is { } summary)
        {
            NoteSpace(ref spaced);
            Paragraph(summary, Style.Text);
        }

        if (note.Items.Count > 0)
        {
            NoteSpace(ref spaced);
        }

        foreach (var item in note.Items)
        {
            NoteBullet(item);
        }

        // Grouped notes: a badge per kind, then its items.
        foreach (var section in note.Sections)
        {
            NoteSpace(ref spaced);
            var (label, state) = section.Kind switch
            {
                ReleaseChange.Added => (host.Texts.NotesAdded, BadgeState.Ok),
                ReleaseChange.Changed => (host.Texts.NotesChanged, BadgeState.Wait),
                ReleaseChange.Fixed => (host.Texts.NotesFixed, BadgeState.Neutral),
                _ => (host.Texts.NotesRemoved, BadgeState.Danger),
            };
            Badge(label, state, compact: true);
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 0.5f)));
            foreach (var item in section.Items)
            {
                NoteBullet(item);
            }
        }
    }

    /// <summary>The space before a part of a note, left out before the first part of a card without a heading.</summary>
    private void NoteSpace(ref bool spaced)
    {
        if (spaced)
        {
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
        }

        spaced = true;
    }

    /// <summary>One line of a release note: a diamond in the house colour and the wrapped text.</summary>
    private void NoteBullet(string item)
    {
        var min = ImGui.GetCursorScreenPos();
        var lineHeight = ImGui.GetTextLineHeight();
        var dot = Px(5f);
        ImGui.GetWindowDrawList().AddQuadFilled(
            min + new Vector2(dot * 0.5f, (lineHeight * 0.5f) - (dot * 0.5f)),
            min + new Vector2(dot, lineHeight * 0.5f),
            min + new Vector2(dot * 0.5f, (lineHeight * 0.5f) + (dot * 0.5f)),
            min + new Vector2(0f, lineHeight * 0.5f),
            Style.House.Fill);
        ImGui.SetCursorScreenPos(min + new Vector2(dot + Px(Style.SpaceUnit * 2.5f), 0f));
        ImGui.PushTextWrapPos(ReadableWrap());
        ImGui.PushStyleColor(ImGuiCol.Text, Style.TextSecondary);
        SafeText.Unformatted(item);
        ImGui.PopStyleColor();
        ImGui.PopTextWrapPos();
        ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
    }
}
