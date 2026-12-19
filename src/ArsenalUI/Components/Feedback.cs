using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>What the player did with a confirm dialog this frame.</summary>
public enum ConfirmResult
{
    /// <summary>The dialog is closed or still open.</summary>
    None,

    /// <summary>The player confirmed.</summary>
    Confirmed,

    /// <summary>The player cancelled, by the button or the Escape key.</summary>
    Cancelled,
}

public sealed partial class ArFrame
{

    /// <summary>Shows <paramref name="text"/> in a themed tooltip while the previous item is hovered.</summary>
    public void Tooltip(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        if (ImGui.IsItemHovered())
        {
            ShowTooltip(text);
        }
    }

    /// <summary>A small question mark that explains the item before it on hover. Use after <c>ImGui.SameLine()</c>.</summary>
    public void HelpMarker(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();

        var lineHeight = ImGui.GetTextLineHeight();
        var size = lineHeight * 0.95f;
        var min = ImGui.GetCursorScreenPos() + new Vector2(0f, (lineHeight - size) * 0.5f);
        ImGui.Dummy(new Vector2(size, lineHeight));
        var hovered = ImGui.IsItemHovered();

        var drawList = ImGui.GetWindowDrawList();
        var center = min + new Vector2(size * 0.5f);
        drawList.AddCircle(center, size * 0.45f, hovered ? Style.AccentText : Style.TextMuted, 24, Px(Style.LineWidth) * 1.2f);
        using (Font(FontRole.Small))
        {
            var mark = ImGui.CalcTextSize("?");
            drawList.AddText(center - (mark * 0.5f), hovered ? Style.AccentText : Style.TextMuted, "?");
        }

        if (hovered)
        {
            ShowTooltip(text);
        }
    }

    /// <summary>Opens the confirm dialog <paramref name="id"/>; draw it every frame with <see cref="ConfirmDialog"/>.</summary>
    public void OpenConfirm(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        ImGui.OpenPopup(id);
    }

    /// <summary>
    /// A modal question with a cancel and a confirm button. Call it every frame; it shows only after
    /// <see cref="OpenConfirm"/>. Escape cancels.
    /// </summary>
    /// <param name="id">The dialog's identifier, as passed to <see cref="OpenConfirm"/>.</param>
    /// <param name="title">The question, short.</param>
    /// <param name="text">What happens on confirm, in a sentence or two.</param>
    /// <param name="confirm">The confirm button's text, a verb: "Delete", "Reset".</param>
    /// <param name="destructive">Draws the confirm button as a danger button.</param>
    public ConfirmResult ConfirmDialog(string id, string title, string text, string confirm, bool destructive = false)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(confirm);
        ThrowIfClosed();

        var result = ConfirmResult.None;
        var viewport = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(viewport.GetCenter(), ImGuiCond.Appearing, new Vector2(0.5f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 6f)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, Px(Style.LineWidth));
        ImGui.PushStyleColor(ImGuiCol.Border, destructive ? Style.Danger.Fill : Style.AccentLine);
        ImGui.PushStyleColor(ImGuiCol.ModalWindowDimBg, 0x66000000u);
        if (ImGui.BeginPopupModal(id, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings))
        {
            Heading(title);
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 2f)));
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + Px(360f));
            ImGui.PushStyleColor(ImGuiCol.Text, Style.TextSecondary);
            ImGui.TextUnformatted(text);
            ImGui.PopStyleColor();
            ImGui.PopTextWrapPos();
            ImGui.Dummy(new Vector2(Px(360f), Px(Style.SpaceUnit * 5f)));

            if (Button(host.Texts.Cancel, ButtonKind.Tonal) || ImGui.IsKeyPressed(ImGuiKey.Escape))
            {
                result = ConfirmResult.Cancelled;
                ImGui.CloseCurrentPopup();
            }

            ImGui.SameLine();
            if (Button(confirm, destructive ? ButtonKind.Danger : ButtonKind.Fill))
            {
                result = ConfirmResult.Confirmed;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }

        ImGui.PopStyleColor(2);
        ImGui.PopStyleVar(2);
        return result;
    }

    private void ShowTooltip(ReadOnlySpan<char> text)
    {
        BeginThemedTooltip(360f);
        ImGui.PushStyleColor(ImGuiCol.Text, Style.Text);
        ImGui.TextUnformatted(text);
        ImGui.PopStyleColor();
        EndThemedTooltip();
    }

    private void ShowTooltip(string text)
    {
        BeginThemedTooltip(360f);
        ImGui.PushStyleColor(ImGuiCol.Text, Style.Text);
        ImGui.TextUnformatted(text);
        ImGui.PopStyleColor();
        EndThemedTooltip();
    }

    /// <summary>
    /// Opens a tooltip in the theme's look: its own frame in the theme's shape and popup colour, the
    /// theme's padding, text wrapped at <paramref name="maxWidth"/>. Cards open under it do not limit
    /// its width. Close with <see cref="EndThemedTooltip"/>.
    /// </summary>
    private void BeginThemedTooltip(float maxWidth)
    {
        ImGui.PushStyleColor(ImGuiCol.PopupBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.Border, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 3.5f), Px(Style.SpaceUnit * 2.5f)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.BeginTooltip();

        // The frame is drawn first, at the size ImGui fitted last frame; a tooltip is hidden on its
        // first frame while ImGui measures it, so the frame never shows at a wrong size.
        var pos = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        painter.Surface(ImGui.GetWindowDrawList(), pos, pos + size, Style.Shape, CornersFor(Style.CardCorner * 0.6f), Style.Popup, Style.Edge, Px(Style.LineWidth));
        ImGui.GetWindowDrawList().AddLine(pos + new Vector2(Px(Style.CardCorner * 0.6f), Px(1f)), new Vector2(pos.X + (size.X * 0.4f), pos.Y + Px(1f)), Style.House.Fill, Px(1.5f));

        tooltipFloors[tooltipDepth++ & 7] = cardFloor;
        cardFloor = cardDepth;
        ImGui.PushTextWrapPos(Px(maxWidth));
        ImGui.PushItemWidth(Px(maxWidth));
    }

    /// <summary>Closes a tooltip opened by <see cref="BeginThemedTooltip"/>.</summary>
    private void EndThemedTooltip()
    {
        ImGui.PopItemWidth();
        ImGui.PopTextWrapPos();
        cardFloor = tooltipFloors[--tooltipDepth & 7];
        ImGui.EndTooltip();
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor(2);
    }

    private readonly int[] tooltipFloors = new int[8];
    private int tooltipDepth;
}
