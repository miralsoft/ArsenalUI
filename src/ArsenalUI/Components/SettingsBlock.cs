using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>The scope of <see cref="ArFrame.SettingsBlock"/>.</summary>
public readonly struct SettingsBlockScope : IDisposable
{
    private readonly ArFrame? frame;
    private readonly ArFrame.LineState line;
    private readonly Drawing.ScopeMark mark;
    private readonly bool hidden;

    internal SettingsBlockScope(ArFrame frame, in ArFrame.LineState line, Drawing.ScopeMark mark, bool hidden)
    {
        this.frame = frame;
        this.line = line;
        this.mark = mark;
        this.hidden = hidden;
    }

    /// <inheritdoc />
    public void Dispose() => frame?.EndSettingsBlock(in line, mark, hidden);
}

public sealed partial class ArFrame
{
    /// <summary>
    /// A block of a settings page that is not a setting row, for example a connection with its
    /// buttons or a notice, made findable by the settings search through its keywords. While the
    /// settings are searched it shows when every word of the query is in the keywords, and is left
    /// out otherwise; with no search it always shows.
    /// </summary>
    /// <param name="keywords">The words it is found by, for example its heading and what it is about.</param>
    public SettingsBlockScope SettingsBlock(string keywords)
    {
        ArgumentNullException.ThrowIfNull(keywords);
        ThrowIfClosed();
        var min = ImGui.GetCursorScreenPos();
        var line = LineState.Here();
        var mark = Drawing.ScopeMark.Here();
        var hidden = !SettingMatches(keywords, null);
        if (hidden)
        {
            ImGui.PushClipRect(min, min, false);
        }
        else if (settingsQuery.Length > 0)
        {
            settingsShown++;
        }

        settingsBlockDepth++;
        ImGui.BeginGroup();
        return new SettingsBlockScope(this, in line, mark, hidden);
    }

    internal void EndSettingsBlock(in LineState line, Drawing.ScopeMark mark, bool hidden)
    {
        settingsBlockDepth = Math.Max(0, settingsBlockDepth - 1);
        if (!mark.Return())
        {
            return;
        }

        ImGui.EndGroup();
        if (hidden)
        {
            ImGui.PopClipRect();
            line.Restore();
            TakeBackSameLine();
        }
    }
}
