using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private const string ClearFiltersText = "Clear filters";

    /// <summary>
    /// A row of filter chips that wraps onto further lines when the width runs out, with a
    /// "clear filters" action at its end while any chip is on.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="labels">The chips' texts.</param>
    /// <param name="selected">One flag per chip, changed by clicks; at least as long as <paramref name="labels"/>.</param>
    /// <returns>True on the frame any chip changed, including when all were cleared.</returns>
    public bool FilterChips(string id, IReadOnlyList<string> labels, bool[] selected)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(selected);
        ThrowIfClosed();
        if (selected.Length < labels.Count)
        {
            throw new ArgumentException("One flag per chip is needed.", nameof(selected));
        }

        var start = ImGui.GetCursorScreenPos();
        var right = start.X + ImGui.GetContentRegionAvail().X;
        var gap = Px(Style.SpaceUnit * 2f);
        var changed = false;
        var any = false;
        var x = start.X;

        ImGui.PushID(id);
        for (var i = 0; i < labels.Count; i++)
        {
            var width = ChipWidth(labels[i], selected[i]);
            if (i > 0)
            {
                if (x + gap + width > right)
                {
                    x = start.X;
                }
                else
                {
                    ImGui.SameLine(0f, gap);
                    x += gap;
                }
            }

            ImGui.PushID(i);
            changed |= Chip(labels[i], ref selected[i]);
            ImGui.PopID();
            x += width;
            any |= selected[i];
        }

        if (any)
        {
            var clearWidth = ImGui.CalcTextSize(ClearFiltersText).X + (Px(Style.ButtonPaddingX) * 2f);
            if (x + gap + clearWidth <= right)
            {
                ImGui.SameLine(0f, gap);
            }

            if (Button(ClearFiltersText, ButtonKind.Text))
            {
                Array.Clear(selected, 0, labels.Count);
                changed = true;
            }
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>The width <see cref="Chip"/> takes for this label and state.</summary>
    private float ChipWidth(string label, bool selected)
    {
        var textSize = ImGui.CalcTextSize(Drawing.Label.Visible(label));
        var markSpace = selected ? (textSize.Y * 0.8f) + Px(Style.SpaceUnit) : 0f;
        return (Px(Style.SpaceUnit * 3f) * 2f) + markSpace + textSize.X;
    }
}
