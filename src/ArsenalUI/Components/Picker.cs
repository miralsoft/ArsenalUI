using System.Numerics;
using ArsenalUI.Core.Search;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>An entry of a <see cref="ArFrame.Picker"/>.</summary>
/// <param name="Label">The name it is found by.</param>
public readonly record struct PickerItem(string Label)
{
    /// <summary>A second line, for example the item level or the set it belongs to, or null.</summary>
    public string? Subtitle { get; init; }

    /// <summary>A game icon id, or null.</summary>
    public uint? GameIcon { get; init; }

    /// <summary>An icon from Dalamud's FontAwesome set, used when there is no game icon, or null.</summary>
    public FontAwesomeIcon? Icon { get; init; }

    /// <summary>The category a filter chip selects it by, the index into the categories given; -1 for none.</summary>
    public int Category { get; init; } = -1;
}

public sealed partial class ArFrame
{
    private const int PickerVisibleRows = 8;

    private readonly Dictionary<uint, PickerState> pickers = [];

    // The matching entries of the open picker, best first; grown to the longest list, never shrunk.
    private int[] pickerIndex = new int[32];
    private int[] pickerScore = new int[32];

    /// <summary>
    /// A choice out of a long list: a field showing the current entry, which opens a panel with a
    /// search, optional category chips and the entries with icon and second line. The search ranks
    /// by fuzzy match; up and down move, Enter chooses, Escape closes.
    /// </summary>
    /// <param name="id">The identifier; anything after "##" is not shown, the rest labels the field.</param>
    /// <param name="index">The chosen entry, or -1 for none; set when the player chooses.</param>
    /// <param name="items">The entries.</param>
    /// <param name="hint">The hint in the empty search, or null for the library's.</param>
    /// <param name="categories">Names of the category chips, matched by <see cref="PickerItem.Category"/>; null for none.</param>
    /// <returns>True on the frame the choice changed.</returns>
    public bool Picker(string id, ref int index, IReadOnlyList<PickerItem> items, string? hint = null, IReadOnlyList<string>? categories = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(items);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return false;
        }

        var key = ImGui.GetID(id);
        if (!pickers.TryGetValue(key, out var state))
        {
            state = new PickerState();
            pickers[key] = state;
        }

        FieldLabel(id);
        var (min, max) = FieldRect(PickerContent(id, items));
        var size = max - min;
        ImGui.PushID(id);
        var clicked = Clickable("##field", size);
        var hovered = ImGui.IsItemHovered();
        if (clicked)
        {
            state.Query = string.Empty;
            state.Cursor = 0;
            state.Focus = true;
            ImGui.OpenPopup("##picker");
        }

        var open = ImGui.IsPopupOpen("##picker");
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, max, Style.Shape, CornersFor(Style.FieldCorner), Style.Field, open ? Style.Accent.Fill : hovered ? Style.AccentLine : Style.CardLine, Px(Style.LineWidth) * (open ? 2f : 1f));
        var padX = Px(Style.SpaceUnit * 3f);
        var lineHeight = ImGui.GetTextLineHeight();
        var x = min.X + padX;
        if (index >= 0 && index < items.Count)
        {
            var current = items[index];
            x += PickerLead(drawList, current, new Vector2(x, min.Y + ((size.Y - lineHeight) * 0.5f)), lineHeight);
            SafeText.Draw(drawList, new Vector2(x, min.Y + ((size.Y - lineHeight) * 0.5f)), Style.Text, current.Label);
        }

        var chevron = size.Y * 0.36f;
        Glyphs.ChevronDown(drawList, new Vector2(max.X - padX - chevron, min.Y + ((size.Y - chevron) * 0.5f)), chevron, open ? Style.Accent.Fill : Style.TextMuted, MathF.Max(1f, Px(Style.LineWidth) * 1.5f));

        var changed = false;
        var width = MathF.Max(size.X, Px(320f));
        ImGui.SetNextWindowPos(new Vector2(min.X, max.Y + Px(Style.SpaceUnit)));
        ImGui.SetNextWindowSize(new Vector2(width, 0f));
        if (BeginMenu("##picker"))
        {
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(Px(Style.SpaceUnit), Px(Style.SpaceUnit * 1.5f)));
            var inner = width - Px(Style.SpaceUnit * 3f);
            if (state.Focus)
            {
                ImGui.SetKeyboardFocusHere();
                state.Focus = false;
            }

            ImGui.PushItemWidth(inner);
            var query = state.Query;
            if (SearchField("##search", ref query, hint ?? host.Texts.PickerSearch))
            {
                state.Query = query;
                state.Cursor = 0;
            }

            ImGui.PopItemWidth();
            if (categories is { Count: > 0 })
            {
                for (var c = -1; c < categories.Count; c++)
                {
                    if (c > -1)
                    {
                        ImGui.SameLine();
                    }

                    var on = state.Category == c;
                    ImGui.PushID(c);
                    if (Chip(c < 0 ? host.Texts.FiltersAll : categories[c], ref on))
                    {
                        state.Category = c;
                        state.Cursor = 0;
                    }

                    ImGui.PopID();
                }
            }

            var count = RankPicker(items, state);
            if (ImGui.IsKeyPressed(ImGuiKey.DownArrow))
            {
                state.Cursor = Math.Min(count - 1, state.Cursor + 1);
                state.ScrollTo = state.Cursor;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.UpArrow))
            {
                state.Cursor = Math.Max(0, state.Cursor - 1);
                state.ScrollTo = state.Cursor;
            }

            var chosen = -1;
            if (count == 0)
            {
                Caption(host.Texts.PaletteNone);
            }
            else
            {
                var rowHeight = (lineHeight * 2f) + Px(Style.SpaceUnit * 2f);
                var listHeight = Math.Min(count, PickerVisibleRows) * (rowHeight + Px(1f));
                ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
                ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(0f, Px(1f)));
                if (ImGui.BeginChild("##entries", new Vector2(inner, listHeight), false, ImGuiWindowFlags.None))
                {
                    var rowWidth = count > PickerVisibleRows ? inner - ImGui.GetStyle().ScrollbarSize - Px(Style.SpaceUnit) : inner;
                    for (var r = 0; r < count; r++)
                    {
                        if (PickerRow(items[pickerIndex[r]], r, r == state.Cursor, pickerIndex[r] == index, rowWidth, rowHeight))
                        {
                            chosen = pickerIndex[r];
                        }

                        if (r == state.ScrollTo)
                        {
                            ImGui.SetScrollHereY(0.5f);
                            state.ScrollTo = -1;
                        }
                    }
                }

                ImGui.EndChild();
                ImGui.PopStyleVar();
                ImGui.PopStyleColor();
            }

            if (count > 0 && ImGui.IsKeyPressed(ImGuiKey.Enter))
            {
                chosen = pickerIndex[Math.Clamp(state.Cursor, 0, count - 1)];
            }

            if (chosen >= 0)
            {
                changed = chosen != index;
                index = chosen;
                ImGui.CloseCurrentPopup();
            }
            else if (ImGui.IsKeyPressed(ImGuiKey.Escape))
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.PopStyleVar();
            EndMenu();
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>Ranks the entries matching the query and category into the index array, best first; returns how many.</summary>
    private int RankPicker(IReadOnlyList<PickerItem> items, PickerState state)
    {
        if (pickerIndex.Length < items.Count)
        {
            pickerIndex = new int[items.Count];
            pickerScore = new int[items.Count];
        }

        var count = 0;
        for (var i = 0; i < items.Count; i++)
        {
            if (state.Category >= 0 && items[i].Category != state.Category)
            {
                continue;
            }

            if (FuzzyMatch.Score(state.Query, items[i].Label) is not { } score)
            {
                continue;
            }

            var slot = count++;
            while (slot > 0 && pickerScore[slot - 1] < score)
            {
                pickerIndex[slot] = pickerIndex[slot - 1];
                pickerScore[slot] = pickerScore[slot - 1];
                slot--;
            }

            pickerIndex[slot] = i;
            pickerScore[slot] = score;
        }

        return count;
    }

    private bool PickerRow(PickerItem item, int row, bool cursor, bool chosen, float width, float height)
    {
        var min = ImGui.GetCursorScreenPos();
        ImGui.PushID(row);
        var clicked = Clickable("##entry", new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();
        var drawList = ImGui.GetWindowDrawList();
        if (cursor || hovered || chosen)
        {
            painter.Fill(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner * 0.6f), 0f, chosen ? Style.AccentSoft : RowHover);
        }

        if (cursor)
        {
            drawList.AddRectFilled(min + new Vector2(0f, height * 0.2f), min + new Vector2(Px(3f), height * 0.8f), Style.Accent.Fill);
        }

        var lineHeight = ImGui.GetTextLineHeight();
        var lead = height - Px(Style.SpaceUnit * 2f);
        var x = min.X + Px(Style.SpaceUnit * 3f);
        x += PickerLead(drawList, item, new Vector2(x, min.Y + Px(Style.SpaceUnit)), lead);
        var block = lineHeight + (item.Subtitle is null ? 0f : lineHeight * 0.9f);
        var top = min.Y + ((height - block) * 0.5f);
        SafeText.Draw(drawList, new Vector2(x, top), chosen ? Style.AccentText : Style.Text, item.Label);
        if (item.Subtitle is not null)
        {
            using var small = Font(FontRole.Small);
            SafeText.Draw(drawList, new Vector2(x, top + lineHeight), Style.TextMuted, item.Subtitle);
        }

        return clicked;
    }

    /// <summary>Draws an entry's game icon or icon at <paramref name="at"/>; returns the room it took.</summary>
    private float PickerLead(ImDrawListPtr drawList, PickerItem item, Vector2 at, float side)
    {
        if (item.GameIcon is { } gameIcon)
        {
            if (TryGameIcon(gameIcon, true, out var handle))
            {
                drawList.AddImage(handle, at, at + new Vector2(side));
            }

            return side + Px(Style.SpaceUnit * 2.5f);
        }

        if (item.Icon is { } icon)
        {
            DrawIcon(drawList, icon, at + new Vector2(side * 0.5f), Style.TextMuted);
            return side + Px(Style.SpaceUnit * 2.5f);
        }

        return 0f;
    }

    private sealed class PickerState
    {
        public string Query { get; set; } = string.Empty;

        public int Category { get; set; } = -1;

        public int Cursor { get; set; }

        public int ScrollTo { get; set; } = -1;

        public bool Focus { get; set; }
    }
}
