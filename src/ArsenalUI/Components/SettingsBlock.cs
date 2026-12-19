using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>The scope of <see cref="ArFrame.SettingsBlock"/>.</summary>
public readonly struct SettingsBlockScope : IDisposable
{
    private readonly ArFrame? frame;
    private readonly Vector2 min;
    private readonly bool hidden;

    internal SettingsBlockScope(ArFrame frame, Vector2 min, bool hidden)
    {
        this.frame = frame;
        this.min = min;
        this.hidden = hidden;
    }

    /// <inheritdoc />
    public void Dispose() => frame?.EndSettingsBlock(min, hidden);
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
        return new SettingsBlockScope(this, min, hidden);
    }

    internal void EndSettingsBlock(Vector2 min, bool hidden)
    {
        ImGui.EndGroup();
        settingsBlockDepth = Math.Max(0, settingsBlockDepth - 1);
        if (hidden)
        {
            ImGui.PopClipRect();
            ImGui.SetCursorScreenPos(min);
        }
    }
}
