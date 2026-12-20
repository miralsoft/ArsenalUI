using System.Numerics;
using ArsenalUI.Core.Search;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private const int MaxSuggestions = 8;

    private readonly int[] suggestionIndex = new int[MaxSuggestions];
    private readonly int[] suggestionScore = new int[MaxSuggestions];
    private readonly Dictionary<uint, string> drafts = [];
    private string? suggestWindowName;

    /// <summary>
    /// A text field with suggestions: while it has focus and text, the closest matches appear
    /// beneath it, best first; a click or Enter takes the first. For item search and the like.
    /// </summary>
    /// <param name="label">The label; anything after "##" is identifier only.</param>
    /// <param name="value">The text.</param>
    /// <param name="suggestions">What may be suggested.</param>
    /// <param name="hint">Grey text while it is empty.</param>
    /// <returns>True on the frame a suggestion was taken.</returns>
    public bool AutoComplete(string label, ref string value, IReadOnlyList<string> suggestions, string? hint = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(suggestions);
        ThrowIfClosed();

        FieldLabel(label);
        var (min, max) = FieldRect();
        var padX = Px(Style.SpaceUnit * 3f);
        DrawFieldShape(label, min, max);
        InnerInput(label, ref value, 256, hint, new Vector2(min.X + padX, min.Y), max.X - min.X - (padX * 2f), max.Y - min.Y);
        var focused = focusedField == ImGui.GetID(label);
        var enter = focused && ImGui.IsKeyPressed(ImGuiKey.Enter);
        EndField(min, max);

        if (!focused || value.Length == 0)
        {
            return false;
        }

        var picked = Suggestions(new Vector2(min.X, max.Y + Px(Style.SpaceUnit)), max.X - min.X, value, suggestions, null, enter);
        if (picked is null)
        {
            return false;
        }

        value = picked;
        return true;
    }

    /// <summary>
    /// A field of tags: the chosen ones as chips with a cross to remove, and a place to type a new
    /// one, added on Enter or taken from the suggestions. Backspace in the empty field removes the
    /// last tag.
    /// </summary>
    /// <param name="label">The label; anything after "##" is identifier only.</param>
    /// <param name="tags">The tags; changed in place.</param>
    /// <param name="suggestions">Tags to suggest while typing, or null to allow anything without suggestions.</param>
    /// <param name="hint">Grey text in the empty place for typing.</param>
    /// <returns>True on the frame a tag was added or removed.</returns>
    public bool TagInput(string label, IList<string> tags, IReadOnlyList<string>? suggestions = null, string? hint = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(tags);
        ThrowIfClosed();

        FieldLabel(label);
        var id = ImGui.GetID(label);
        var draft = drafts.TryGetValue(id, out var stored) ? stored : string.Empty;
        var width = MathF.Max(Px(120f), ImGui.CalcItemWidth());
        var min = ImGui.GetCursorScreenPos();
        var pad = Px(Style.SpaceUnit * 2f);
        var lineHeight = ImGui.GetTextLineHeight();
        var chipHeight = lineHeight + Px(Style.SpaceUnit * 1.5f);
        var cross = chipHeight * 0.5f;
        var gap = Px(Style.SpaceUnit * 1.5f);

        // Lay the chips out first, so the field knows its height before it is drawn.
        var x = min.X + pad;
        var y = min.Y + pad;
        for (var i = 0; i < tags.Count; i++)
        {
            var w = SafeText.Size(tags[i]).X + (pad * 2f) + cross;
            if (x + w > min.X + width - pad && x > min.X + pad)
            {
                x = min.X + pad;
                y += chipHeight + gap;
            }

            x += w + gap;
        }

        var inputWidth = Px(90f);
        if (x + inputWidth > min.X + width - pad && x > min.X + pad)
        {
            x = min.X + pad;
            y += chipHeight + gap;
        }

        var max = new Vector2(min.X + width, MathF.Max(min.Y + Px(Style.FieldHeight), y + chipHeight + pad));
        DrawFieldShape(label, min, max);

        var changed = false;
        var drawList = ImGui.GetWindowDrawList();
        x = min.X + pad;
        y = min.Y + pad;
        ImGui.PushID(label);
        for (var i = 0; i < tags.Count; i++)
        {
            var textWidth = SafeText.Size(tags[i]).X;
            var w = textWidth + (pad * 2f) + cross;
            if (x + w > min.X + width - pad && x > min.X + pad)
            {
                x = min.X + pad;
                y += chipHeight + gap;
            }

            var chipMin = new Vector2(x, y);
            painter.Surface(drawList, chipMin, chipMin + new Vector2(w, chipHeight), Style.Shape, CornersFor(Style.ChipCorner * 0.6f), Style.AccentSoft, Style.AccentLine, Px(Style.LineWidth));
            SafeText.Draw(drawList, chipMin + new Vector2(pad, (chipHeight - lineHeight) * 0.5f), Style.AccentText, tags[i]);
            var crossMin = chipMin + new Vector2(pad + textWidth + (pad * 0.5f), (chipHeight - cross) * 0.5f);
            ImGui.SetCursorScreenPos(crossMin);
            ImGui.PushID(i);
            if (Clickable("##remove", new Vector2(cross)))
            {
                tags.RemoveAt(i);
                changed = true;
                ImGui.PopID();
                break;
            }

            Glyphs.Cross(drawList, crossMin, cross, ImGui.IsItemHovered() ? Style.Text : Style.AccentText, MathF.Max(1f, Px(Style.LineWidth) * 1.3f));
            ImGui.PopID();
            x += w + gap;
        }

        if (x + inputWidth > min.X + width - pad && x > min.X + pad)
        {
            x = min.X + pad;
            y += chipHeight + gap;
        }

        var rest = MathF.Max(inputWidth, min.X + width - pad - x);
        InnerInput("##draft", ref draft, 64, tags.Count == 0 ? hint : null, new Vector2(x, y), rest, chipHeight);
        var focused = focusedField == ImGui.GetID("##draft");
        if (focused && ImGui.IsKeyPressed(ImGuiKey.Enter) && draft.Trim().Length > 0 && suggestions is null)
        {
            changed |= AddTag(tags, draft.Trim());
            draft = string.Empty;
        }
        else if (focused && ImGui.IsKeyPressed(ImGuiKey.Backspace) && draft.Length == 0 && tags.Count > 0)
        {
            tags.RemoveAt(tags.Count - 1);
            changed = true;
        }

        ImGui.PopID();
        EndField(min, max);

        if (focused && draft.Length > 0 && suggestions is not null)
        {
            var picked = Suggestions(new Vector2(min.X, max.Y + Px(Style.SpaceUnit)), width, draft, suggestions, tags, ImGui.IsKeyPressed(ImGuiKey.Enter));
            if (picked is not null)
            {
                changed |= AddTag(tags, picked);
                draft = string.Empty;
            }
        }

        if (draft.Length > 0)
        {
            drafts[id] = draft;
        }
        else
        {
            drafts.Remove(id);
        }

        return changed;

        static bool AddTag(IList<string> list, string tag)
        {
            if (list.Contains(tag))
            {
                return false;
            }

            list.Add(tag);
            return true;
        }
    }

    /// <summary>
    /// The suggestion list under a field: its own small window that never takes the keyboard from
    /// the field, named with the plugin id like every root-level window of the library.
    /// </summary>
    private string? Suggestions(Vector2 at, float width, string query, IReadOnlyList<string> items, IList<string>? exclude, bool takeFirst)
    {
        var count = 0;
        for (var i = 0; i < items.Count; i++)
        {
            if (exclude is not null && exclude.Contains(items[i]))
            {
                continue;
            }

            if (FuzzyMatch.Score(query, items[i]) is not { } score)
            {
                continue;
            }

            // Insert into the short list, best first, without allocating.
            var slot = count < MaxSuggestions ? count++ : MaxSuggestions;
            while (slot > 0 && suggestionScore[slot - 1] < score)
            {
                if (slot < MaxSuggestions)
                {
                    suggestionIndex[slot] = suggestionIndex[slot - 1];
                    suggestionScore[slot] = suggestionScore[slot - 1];
                }

                slot--;
            }

            if (slot < MaxSuggestions)
            {
                suggestionIndex[slot] = i;
                suggestionScore[slot] = score;
            }
        }

        if (count == 0)
        {
            return null;
        }

        if (takeFirst)
        {
            return items[suggestionIndex[0]];
        }

        suggestWindowName ??= $"##{PluginId}.suggestions";
        string? picked = null;
        ImGui.SetNextWindowPos(at);
        ImGui.SetNextWindowSize(new Vector2(width, 0f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 1.5f)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, Px(Style.LineWidth));
        ImGui.PushStyleColor(ImGuiCol.WindowBg, Style.Popup);
        ImGui.PushStyleColor(ImGuiCol.Border, Style.AccentLine);
        // Tooltip keeps the list above every window without taking the keyboard from the field.
        const ImGuiWindowFlags flags = ImGuiWindowFlags.Tooltip | ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav
            | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoDocking;
        if (ImGui.Begin(suggestWindowName, flags))
        {
            ScaleText();
            var rowHeight = ImGui.GetTextLineHeight() + Px(Style.SpaceUnit * 2.5f);
            for (var r = 0; r < count; r++)
            {
                var text = items[suggestionIndex[r]];
                var rowMin = ImGui.GetCursorScreenPos();
                var rowSize = new Vector2(width - Px(Style.SpaceUnit * 3f), rowHeight);
                ImGui.PushID(r);
                if (Clickable("##suggestion", rowSize))
                {
                    picked = text;
                }

                var hovered = ImGui.IsItemHovered();
                ImGui.PopID();
                var list = ImGui.GetWindowDrawList();
                if (hovered || r == 0)
                {
                    list.AddRectFilled(rowMin, rowMin + rowSize, r == 0 ? Style.AccentSoft : Style.Card);
                }

                SafeText.Draw(list, rowMin + new Vector2(Px(Style.SpaceUnit * 2f), (rowHeight - ImGui.GetTextLineHeight()) * 0.5f), r == 0 ? Style.AccentText : Style.Text, text);
            }
        }

        ImGui.End();
        ImGui.PopStyleColor(2);
        ImGui.PopStyleVar(2);
        return picked;
    }
}
