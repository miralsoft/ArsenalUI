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
    private bool wanted = true;
    private bool loaded = true;

    internal ServerInfoEntry(IDtrBar dtrBar, string title, string text, Action onClick)
    {
        entry = dtrBar.Get(title);
        entry.Text = text;
        entry.OnClick = e =>
        {
            if (e.ClickType == MouseClickType.Right && RightClick is { } rightClick)
            {
                rightClick();
            }
            else
            {
                onClick();
            }
        };
        entry.Shown = true;
    }

    /// <summary>What a right-click does, for example switching the plugin's automation; null makes it act like a left click.</summary>
    public Action? RightClick { get; set; }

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

    /// <summary>
    /// Whether the plugin wants the entry shown. Before a character is logged in the host keeps it
    /// out of the bar regardless, when it knows the client state, without changing this value.
    /// </summary>
    public bool Shown
    {
        get => wanted;
        set
        {
            wanted = value;
            Apply();
        }
    }

    internal void Sync(bool characterLoaded)
    {
        if (loaded != characterLoaded)
        {
            loaded = characterLoaded;
            Apply();
        }
    }

    private void Apply()
    {
        if (!disposed)
        {
            entry.Shown = wanted && loaded;
        }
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
