using System.Numerics;
using ArsenalUI.Core.Editing;
using Dalamud.Bindings.ImGui;
using ArsenalUI.Drawing;

namespace ArsenalUI;

/// <summary>A saved combination of filters, for <see cref="ArFrame.SavedViews"/>.</summary>
/// <param name="Name">The name the player gave it.</param>
/// <param name="State">The filters as the plugin writes them, for example a search with filter tokens.</param>
public sealed record SavedView(string Name, string State);

public sealed partial class ArFrame
{
    private readonly Dictionary<uint, string> viewNames = [];

    /// <summary>
    /// Applies a click on a row to a selection with the modifiers held: a plain click chooses it,
    /// Ctrl adds or takes it away, Shift chooses the range. Call it when a table row or list entry
    /// reports a click.
    /// </summary>
    public void Select<TKey>(MultiSelection<TKey> selection, TKey key, IReadOnlyList<TKey> order)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(order);
        ThrowIfClosed();
        var io = ImGui.GetIO();
        selection.Click(key, io.KeyCtrl, io.KeyShift, order);
    }

    /// <summary>
    /// Chooses every entry on Ctrl+A while this window has focus and no text field is being typed
    /// in; returns true on that frame.
    /// </summary>
    public bool SelectAllShortcut<TKey>(MultiSelection<TKey> selection, IReadOnlyList<TKey> order)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(order);
        ThrowIfClosed();
        var io = ImGui.GetIO();
        if (io.KeyCtrl && !io.WantTextInput && ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && ImGui.IsKeyPressed(ImGuiKey.A, false))
        {
            selection.SelectAll(order);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Saved views as chips: a click applies one, the one matching <paramref name="currentState"/>
    /// is marked, right-click deletes, and the last chip saves the current filters under a name.
    /// The plugin stores <paramref name="views"/>.
    /// </summary>
    /// <returns>The view chosen this frame, to apply; null otherwise.</returns>
    public SavedView? SavedViews(string id, IList<SavedView> views, string currentState)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(currentState);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        SavedView? chosen = null;
        var remove = -1;
        var lineHeight = ImGui.GetTextLineHeight();
        var drawList = ImGui.GetWindowDrawList();
        ImGui.PushID(id);
        for (var i = 0; i < views.Count; i++)
        {
            var view = views[i];
            var size = new Vector2(SafeText.Size(view.Name).X + Px(Style.SpaceUnit * 6f), lineHeight + Px(Style.SpaceUnit * 2.5f));
            if (i > 0)
            {
                ImGui.SameLine(0f, Px(Style.SpaceUnit * 1.5f));
            }

            WrapIfNeeded(size.X);
            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(i);
            if (Clickable("##view", size))
            {
                chosen = view;
            }

            var hovered = ImGui.IsItemHovered();
            if (ImGui.BeginPopupContextItem("##view-menu"))
            {
                ScaleText();
                if (ImGui.MenuItem(host.Texts.ViewDelete))
                {
                    remove = i;
                }

                ImGui.EndPopup();
            }

            ImGui.PopID();
            var active = string.Equals(view.State, currentState, StringComparison.Ordinal);
            painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner), active ? Style.AccentSoft : hovered ? Style.Card : Style.Field, active ? Style.Accent.Fill : Style.Edge, Px(1f));
            SafeText.Draw(drawList, min + new Vector2(Px(Style.SpaceUnit * 3f), (size.Y - lineHeight) * 0.5f), active ? Style.AccentText : Style.Text, view.Name);
            if (hovered)
            {
                ShowTooltip(host.Texts.ViewHint);
            }
        }

        // Saving the current filters.
        var label = host.Texts.ViewSave;
        var saveSize = new Vector2(SafeText.Size(label).X + lineHeight + Px(Style.SpaceUnit * 6f), lineHeight + Px(Style.SpaceUnit * 2.5f));
        if (views.Count > 0)
        {
            ImGui.SameLine(0f, Px(Style.SpaceUnit * 1.5f));
        }

        WrapIfNeeded(saveSize.X);
        var saveMin = ImGui.GetCursorScreenPos();
        if (Clickable("##save", saveSize))
        {
            viewNames[key] = string.Empty;
            ImGui.OpenPopup("##save-view");
        }

        var saveHovered = ImGui.IsItemHovered();
        painter.Stroke(drawList, saveMin, saveMin + saveSize, Style.Shape, CornersFor(Style.ChipCorner), Px(0.5f), saveHovered ? Style.HouseText : Style.Edge, Px(1f));
        var plus = saveMin + new Vector2(Px(Style.SpaceUnit * 3f) + (lineHeight * 0.4f), saveSize.Y * 0.5f);
        var arm = lineHeight * 0.25f;
        drawList.AddLine(plus - new Vector2(arm, 0f), plus + new Vector2(arm, 0f), Style.TextSecondary, Px(1.5f));
        drawList.AddLine(plus - new Vector2(0f, arm), plus + new Vector2(0f, arm), Style.TextSecondary, Px(1.5f));
        SafeText.Draw(drawList, saveMin + new Vector2(Px(Style.SpaceUnit * 4f) + lineHeight * 0.8f, (saveSize.Y - lineHeight) * 0.5f), Style.TextSecondary, label);

        ImGui.PushStyleColor(ImGuiCol.PopupBg, Style.Popup);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 3f)));
        if (ImGui.BeginPopup("##save-view"))
        {
            ScaleText();
            var name = viewNames.TryGetValue(key, out var n) ? n : string.Empty;
            ImGui.PushItemWidth(Px(220f));
            if (ImGui.IsWindowAppearing())
            {
                ImGui.SetKeyboardFocusHere();
            }

            if (TextField(host.Texts.ViewName, ref name, 48))
            {
                viewNames[key] = name;
            }

            ImGui.PopItemWidth();
            var valid = name.Trim().Length > 0;
            if (Button(host.Texts.ViewSaveConfirm, ButtonKind.Fill, valid) || (valid && ImGui.IsKeyPressed(ImGuiKey.Enter)))
            {
                var trimmed = name.Trim();
                var existing = -1;
                for (var i = 0; i < views.Count; i++)
                {
                    if (string.Equals(views[i].Name, trimmed, StringComparison.CurrentCultureIgnoreCase))
                    {
                        existing = i;
                    }
                }

                if (existing >= 0)
                {
                    views[existing] = new SavedView(trimmed, currentState);
                }
                else
                {
                    views.Add(new SavedView(trimmed, currentState));
                }

                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }

        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        if (remove >= 0)
        {
            views.RemoveAt(remove);
        }

        ImGui.PopID();
        return chosen;
    }
}
