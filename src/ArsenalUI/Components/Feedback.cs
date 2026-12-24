using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>Which button of a <see cref="ArFrame.DialogButtons"/> pair was clicked this frame.</summary>
public enum DialogChoice
{
    /// <summary>Neither.</summary>
    None,

    /// <summary>The primary action.</summary>
    Primary,

    /// <summary>The secondary action, usually cancel.</summary>
    Secondary,
}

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

    /// <summary>
    /// The buttons that end a dialog: the secondary action as a quiet button, then the primary one
    /// filled, flush right, with the same order and spacing in every dialog.
    /// </summary>
    /// <param name="primary">The primary action, a verb: "Save", "Delete".</param>
    /// <param name="secondary">The secondary action, usually "Cancel".</param>
    /// <param name="primaryEnabled">Whether the primary action can be clicked now.</param>
    /// <param name="destructive">Draws the primary action as a danger button.</param>
    public DialogChoice DialogButtons(string primary, string secondary, bool primaryEnabled = true, bool destructive = false)
    {
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(secondary);
        ThrowIfClosed();
        var gap = Px(Style.SpaceUnit * 2f);
        var pad = Px(Style.ButtonPaddingX) * 2f;
        var total = SafeText.Size(Label.Visible(primary)).X + SafeText.Size(Label.Visible(secondary)).X + (pad * 2f) + gap;
        var start = ImGui.GetCursorScreenPos();
        var left = MathF.Max(start.X, RightEdge() - total);
        ImGui.SetCursorScreenPos(new Vector2(left, start.Y));
        var choice = DialogChoice.None;
        if (Button(secondary, ButtonKind.Tonal))
        {
            choice = DialogChoice.Secondary;
        }

        ImGui.SameLine(0f, gap);
        if (Button(primary, destructive ? ButtonKind.Danger : ButtonKind.Fill, primaryEnabled))
        {
            choice = DialogChoice.Primary;
        }

        return choice;
    }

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
        // A "?" right after a heading that stays, stays with it.
        if (!AfterHeading() && LeftOutBySearch())
        {
            return;
        }

        var lineHeight = ImGui.GetTextLineHeight();
        var size = lineHeight * 0.95f;
        CentreOnLine(lineHeight);
        var min = ImGui.GetCursorScreenPos() + new Vector2(0f, (lineHeight - size) * 0.5f);
        ImGui.Dummy(new Vector2(size, lineHeight));
        var hovered = ImGui.IsItemHovered();

        var drawList = ImGui.GetWindowDrawList();
        var center = min + new Vector2(size * 0.5f);
        drawList.AddCircle(center, size * 0.45f, hovered ? Style.AccentText : Style.TextMuted, 24, Px(Style.LineWidth) * 1.2f);
        using (Font(FontRole.Small))
        {
            var mark = SafeText.Size("?");
            SafeText.Draw(drawList, center - (mark * 0.5f), hovered ? Style.AccentText : Style.TextMuted, "?");
        }

        if (hovered)
        {
            ShowTooltip(text);
        }
    }

    /// <summary>Opens the confirm dialog <paramref name="id"/>; draw it every frame with <see cref="ConfirmDialog(string, string, string, string, bool)"/>.</summary>
    public void OpenConfirm(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        openDialogs.Add(key);
        dialogSeen[key] = -1;
    }

    // The frame each open dialog was drawn last; -1 until its first frame. A dialog whose window
    // was not drawn in the frame before, closed by the launcher or a command, counts as cancelled.
    private readonly Dictionary<uint, int> dialogSeen = [];

    // The dialogs that are open, by the id they were opened with in their window.
    private readonly HashSet<uint> openDialogs = [];
    private readonly Dictionary<uint, string> dialogNames = [];

    /// <summary>
    /// A modal question with a cancel and a confirm button. Call it every frame; it shows only after
    /// <see cref="OpenConfirm"/>. Its window is darkened underneath and takes no clicks; only cancel,
    /// confirm or Escape close it.
    /// </summary>
    /// <param name="id">The dialog's identifier, as passed to <see cref="OpenConfirm"/>.</param>
    /// <param name="title">The question, short.</param>
    /// <param name="text">What happens on confirm, in a sentence or two.</param>
    /// <param name="confirm">The confirm button's text, a verb: "Delete", "Reset".</param>
    /// <param name="destructive">Draws the confirm button as a danger button.</param>
    public ConfirmResult ConfirmDialog(string id, string title, string text, string confirm, bool destructive = false) => ConfirmDialog(id, title, text, confirm, destructive, true);

    /// <summary>
    /// The confirm dialog, its confirm button greyed while <paramref name="confirmEnabled"/> is false,
    /// for example while the call a previous confirm started is still running.
    /// </summary>
    public ConfirmResult ConfirmDialog(string id, string title, string text, string confirm, bool destructive, bool confirmEnabled)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(confirm);
        ThrowIfClosed();

        var result = ConfirmResult.None;

        // Not an ImGui modal: ImGui dims a modal's background at the end of the frame with the
        // style of the whole game, a pale veil over everything and over the dialog. Nor an ImGui
        // popup, which closes on a click beside it. A window of its own lies over the plugin's
        // window and darkens it, taking every click, and the dialog is a window above it; both come
        // to the front every frame while it is open, so it stays until it is answered.
        var key = ImGui.GetID(id);
        if (!openDialogs.Contains(key))
        {
            return result;
        }

        var frame = ImGui.GetFrameCount();
        var seen = dialogSeen.GetValueOrDefault(key, -1);
        if (seen >= 0 && frame - seen > 1)
        {
            openDialogs.Remove(key);
            return ConfirmResult.Cancelled;
        }

        // Brought to the front only on the frame it opens: focusing a window every frame would
        // drop every press in every other window, and in its own buttons too.
        var opening = seen < 0;
        dialogSeen[key] = frame;

        if (!dialogNames.TryGetValue(key, out var name))
        {
            name = "##" + host.PluginId + ".dialog." + key.ToString(System.Globalization.CultureInfo.InvariantCulture);
            dialogNames[key] = name;
        }

        var areaMin = currentWindow is not null ? windowMin : ImGui.GetWindowPos();
        var areaMax = currentWindow is not null ? windowMax : areaMin + ImGui.GetWindowSize();
        DialogVeil(areaMin, areaMax, opening);

        ImGui.SetNextWindowPos((areaMin + areaMax) * 0.5f, ImGuiCond.Appearing, new Vector2(0.5f));
        if (opening)
        {
            ImGui.SetNextWindowFocus();
        }
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, WindowPad(Style.SpaceUnit * 6f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, 0u);
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoMove;
        if (ImGui.Begin(name, flags))
        {
            ScaleText();
            // Its frame in the theme's shape, edged in the danger colour for a destructive question.
            var pos = ImGui.GetWindowPos();
            var size = ImGui.GetWindowSize();
            FloatingFrame(ImGui.GetWindowDrawList(), pos, pos + size, null, destructive ? Style.Danger.Fill : null);
            Heading(title);
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 2f)));
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + Px(360f));
            ImGui.PushStyleColor(ImGuiCol.Text, Style.TextSecondary);
            SafeText.Unformatted(text);
            ImGui.PopStyleColor();
            ImGui.PopTextWrapPos();
            ImGui.Dummy(new Vector2(Px(360f), Px(Style.SpaceUnit * 5f)));

            var choice = DialogButtons(confirm, host.Texts.Cancel, confirmEnabled, destructive);
            if (choice == DialogChoice.Secondary || ImGui.IsKeyPressed(ImGuiKey.Escape))
            {
                result = ConfirmResult.Cancelled;
            }
            else if (choice == DialogChoice.Primary)
            {
                result = ConfirmResult.Confirmed;
            }
        }

        ImGui.End();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar(2);
        if (result != ConfirmResult.None)
        {
            openDialogs.Remove(key);
            dialogSeen.Remove(key);
        }

        return result;
    }

    /// <summary>
    /// The veil under an open dialog: a window over <paramref name="min"/> to <paramref name="max"/>
    /// that darkens it in the window's shape and takes every click.
    /// </summary>
    private void DialogVeil(Vector2 min, Vector2 max, bool opening)
    {
        veilName ??= "##" + host.PluginId + ".dialog-veil";
        ImGui.SetNextWindowPos(min);
        ImGui.SetNextWindowSize(max - min);
        if (opening)
        {
            ImGui.SetNextWindowFocus();
        }
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        // In front on the frame it opens; after that a click on it no longer brings it over the dialog.
        var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoMove
            | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollbar
            | (opening ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoBringToFrontOnFocus);
        if (ImGui.Begin(veilName, flags))
        {
            ScaleText();
            painter.Fill(ImGui.GetWindowDrawList(), min, max, Style.Shape, WindowCorners(), 0f, 0x8C000000u);
            // Takes the clicks meant for the window under it; a click here does nothing.
            ImGui.InvisibleButton("##veil", Vector2.Max(max - min, Vector2.One));
        }

        ImGui.End();
        ImGui.PopStyleVar(2);
    }

    private string? veilName;

    private void ShowTooltip(ReadOnlySpan<char> text)
    {
        BeginThemedTooltip(360f);
        ImGui.PushStyleColor(ImGuiCol.Text, Style.Text);
        SafeText.Unformatted(text);
        ImGui.PopStyleColor();
        EndThemedTooltip();
    }

    private void ShowTooltip(string text)
    {
        BeginThemedTooltip(360f);
        ImGui.PushStyleColor(ImGuiCol.Text, Style.Text);
        SafeText.Unformatted(text);
        ImGui.PopStyleColor();
        EndThemedTooltip();
    }

    /// <summary>
    /// Opens a tooltip in the theme's look: its own frame in the theme's shape and popup colour, the
    /// theme's padding, text wrapped at <paramref name="maxWidth"/>. The card, table cell or setting row it
    /// was opened from does not limit its width. Close with <see cref="EndThemedTooltip"/>.
    /// </summary>
    private void BeginThemedTooltip(float maxWidth)
    {
        ImGui.PushStyleColor(ImGuiCol.PopupBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.Border, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, WindowPad(Style.SpaceUnit * 3.5f, Style.SpaceUnit * 2.5f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.BeginTooltip();
        ScaleText();

        // The frame is drawn first, at the size ImGui fitted last frame; a tooltip is hidden on its
        // first frame while ImGui measures it, so the frame never shows at a wrong size.
        // A second tooltip begun in the same frame goes into the same ImGui window, under the first
        // one's text: the frame is drawn once, so it never covers that text, and a gap parts the two.
        var frame = ImGui.GetFrameCount();
        if (themedTooltipFrame == frame && tooltipDepth == 0)
        {
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 2f)));
        }
        else
        {
            var pos = ImGui.GetWindowPos();
            var size = ImGui.GetWindowSize();
            FloatingFrame(ImGui.GetWindowDrawList(), pos, pos + size);
        }

        themedTooltipFrame = frame;

        tooltipFloors[tooltipDepth++ & 7] = cardFloor;
        cardFloor = cardDepth;

        // Every text in it wraps at the same place, ImGui's and the library's, from the first frame on:
        // the tooltip's own size follows its content and would make it narrower every frame.
        OpenRoom(ImGui.GetCursorScreenPos().X, ImGui.GetWindowPos().X + Px(maxWidth));
        ImGui.PushTextWrapPos(Px(maxWidth));
        ImGui.PushItemWidth(Px(maxWidth));
    }

    /// <summary>Closes a tooltip opened by <see cref="BeginThemedTooltip"/>.</summary>
    private void EndThemedTooltip()
    {
        ImGui.PopItemWidth();
        ImGui.PopTextWrapPos();
        CloseRoom();
        cardFloor = tooltipFloors[--tooltipDepth & 7];
        ImGui.EndTooltip();
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor(2);
    }

    private readonly int[] tooltipFloors = new int[8];
    private int tooltipDepth;
    private int themedTooltipFrame = -1;
}
