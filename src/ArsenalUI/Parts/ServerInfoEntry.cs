using Dalamud.Game.Gui.Dtr;
using Dalamud.Plugin.Services;

namespace ArsenalUI;

/// <summary>
/// The plugin's entry in Dalamud's server info bar: a short text that opens the plugin on click.
/// It is also the way back when the launcher icon is hidden (Dalamud profile, reachability).
/// Created through <see cref="ArsenalUi.AddServerInfoEntry"/> and removed with the host.
/// </summary>
public sealed class ServerInfoEntry : IDisposable
{
    private readonly IDtrBarEntry entry;
    private bool disposed;

    internal ServerInfoEntry(IDtrBar dtrBar, string title, string text, Action onClick)
    {
        entry = dtrBar.Get(title);
        entry.Text = text;
        entry.OnClick = _ => onClick();
        entry.Shown = true;
    }

    /// <summary>The text shown in the bar.</summary>
    public string Text
    {
        set => entry.Text = value;
    }

    /// <summary>The tooltip, or null for none.</summary>
    public string? Tooltip
    {
        set => entry.Tooltip = value is null ? null : (Dalamud.Game.Text.SeStringHandling.SeString)value;
    }

    /// <summary>Whether the entry is shown.</summary>
    public bool Shown
    {
        get => entry.Shown;
        set => entry.Shown = value;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        entry.Remove();
    }
}
