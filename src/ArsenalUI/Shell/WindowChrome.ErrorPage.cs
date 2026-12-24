using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>A page of an <see cref="ArsenalWindow"/> that threw while it was drawn.</summary>
/// <param name="Page">The page, as <see cref="ArsenalWindow.Page"/> counts it.</param>
/// <param name="Error">What it threw.</param>
public sealed record PageFailure(int Page, Exception Error)
{
    /// <summary>The exception's type, message and stack, as "Copy details" puts them on the clipboard.</summary>
    public string Details { get; } = Error?.ToString() ?? string.Empty;
}

/// <summary>Raised once when a page of an <see cref="ArsenalWindow"/> throws while it is drawn.</summary>
public sealed class PageFailedEventArgs : EventArgs
{
    internal PageFailedEventArgs(PageFailure failure) => Failure = failure;

    /// <summary>The page and what it threw.</summary>
    public PageFailure Failure { get; }
}

public sealed partial class ArFrame
{
    /// <summary>
    /// Draws the window's page, or its error page when it threw before. A page that throws is not
    /// passed on to Dalamud, which would replace the whole window with its error panel: the library
    /// closes what the page left open (its own scopes, then ImGui's windows, groups, ids and style
    /// pushes down to the content area), keeps the error for that page and raises it once.
    /// </summary>
    /// <returns>True when the page threw this frame and the content area was recovered.</returns>
    private bool DrawPageGuarded(ArsenalWindow window)
    {
        if (window.PageFailures.TryGetValue(window.Page, out var failed))
        {
            DrawErrorPage(window, failed);
            return false;
        }

        var content = ImGuiP.GetCurrentWindow().ID;
        var cardsBefore = cardDepth;
        var floorBefore = cardFloor;
        var blocksBefore = settingsBlockDepth;
        try
        {
            window.DrawContent(this);
            return false;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            RecoverAfterPageError(content, cardsBefore, floorBefore, blocksBefore);
            var failure = new PageFailure(window.Page, error);
            window.PageFailures[window.Page] = failure;
            window.RaisePageFailed(failure);
            return true;
        }
    }

    /// <summary>Closes what a page left open when it threw: the library's scopes first, then ImGui's.</summary>
    private void RecoverAfterPageError(uint content, int cardsBefore, int floorBefore, int blocksBefore)
    {
        // The library's own scopes; a page with "using" has closed most of them already.
        tableContentRight = -1f;
        flowAutoWidth = false;
        flowOpen = false;
        sameWidthOpen = false;
        flowBlockTop = float.MinValue;
        roomDepth = 0;
        shortOpen = false;
        settingsBlockDepth = blocksBefore;
        EndTable();
        EndSettingRow();
        while (cardDepth > cardsBefore)
        {
            EndCard();
        }

        // ImGui's: every window the page began and did not end, then the content area's own stacks.
        for (var guard = 0; guard < 32; guard++)
        {
            var current = ImGuiP.GetCurrentWindow();
            if (current.ID == content)
            {
                break;
            }

            ImGuiP.ErrorCheckEndWindowRecover(null);
            if ((current.Flags & ImGuiWindowFlags.Popup) != 0)
            {
                ImGui.EndPopup();
            }
            else if ((current.Flags & ImGuiWindowFlags.ChildWindow) != 0)
            {
                ImGui.EndChild();
            }
            else
            {
                ImGui.End();
            }
        }

        ImGuiP.ErrorCheckEndWindowRecover(null);
        tooltipDepth = 0;
        menuDepth = 0;
        cardFloor = floorBefore;
    }

    /// <summary>
    /// The error page in the content area: what happened in the player's words, that the game is
    /// not affected, try again, report and copy, and the technical details folded away.
    /// </summary>
    private void DrawErrorPage(ArsenalWindow window, PageFailure failure)
    {
        var texts = host.Texts;
        Space(Spacing.Section);
        var lineHeight = ImGui.GetTextLineHeight();
        var mark = lineHeight * 2f;
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(mark, mark));
        Glyphs.Exclamation(ImGui.GetWindowDrawList(), min, mark, Style.Danger.Text, MathF.Max(1f, Px(2.5f)));
        ImGui.SameLine(0f, Px(Style.SpaceUnit * 4f));
        using (Beside("##error-text"))
        {
            using (Font(FontRole.Heading))
            {
                Paragraph(window.ErrorPageTitle ?? texts.ErrorPageTitle, Style.Title);
            }

            Paragraph(texts.ErrorPageSafe);
        }

        Space(Spacing.Section);
        if (Button(texts.ErrorPageRetry, FontAwesomeIcon.Redo, ButtonKind.Fill))
        {
            window.PageFailures.Remove(window.Page);
        }

        if (window.ReportProblem is { } report)
        {
            ImGui.SameLine();
            if (Button(texts.ErrorPageReport, FontAwesomeIcon.Bug, ButtonKind.Tonal))
            {
                report(failure);
            }
        }

        ImGui.SameLine();
        if (Button(texts.ErrorPageCopy, FontAwesomeIcon.Copy, ButtonKind.Text))
        {
            ImGui.SetClipboardText(failure.Details);
        }

        Space(Spacing.Section);
        if (Section(texts.ErrorPageDetails, defaultOpen: false))
        {
            using (Font(FontRole.Small))
            {
                Paragraph(failure.Details, Style.TextMuted);
            }
        }

    }
}
