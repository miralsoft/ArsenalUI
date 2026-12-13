using ArsenalUI.Core.Themes;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;

namespace ArsenalUI.Drawing;

/// <summary>
/// One font handle per sized role, built through the plugin's own font atlas, so they belong to
/// the plugin and are released with the host. Until a face is chosen per role (open-points.md),
/// every role is Dalamud's default font at the theme's size; Dalamud applies its global scale to
/// the atlas, so sizes here are unscaled. A handle that is not built yet is simply not pushed:
/// text falls back to the current font for a frame or two rather than waiting.
/// </summary>
internal sealed class FontSet : IDisposable
{
    private readonly IUiBuilder uiBuilder;
    private IFontHandle? small;
    private IFontHandle? heading;
    private IFontHandle? title;
    private IFontHandle? display;
    private (float Small, float Heading, float Title, float Display) sizes;

    public FontSet(IUiBuilder uiBuilder, ThemeStyle style)
    {
        this.uiBuilder = uiBuilder;
        Update(style);
    }

    /// <summary>The icon font, for title bar buttons.</summary>
    public IFontHandle Icons => uiBuilder.IconFontHandle;

    /// <summary>Rebuilds the handles whose size the theme changed; keeps the rest.</summary>
    public void Update(ThemeStyle style)
    {
        var wanted = (style.SmallSize, style.HeadingSize, style.TitleSize, style.DisplaySize);
        if (small is not null && wanted == sizes)
        {
            return;
        }

        Release();
        sizes = wanted;
        small = Create(wanted.SmallSize);
        heading = Create(wanted.HeadingSize);
        title = Create(wanted.TitleSize);
        display = Create(wanted.DisplaySize);
    }

    /// <summary>The handle for a role, or null for body text, which uses the current font.</summary>
    public IFontHandle? For(FontRole role) => role switch
    {
        FontRole.Small => small,
        FontRole.Heading => heading,
        FontRole.Title => title,
        FontRole.Display => display,
        _ => null,
    };

    public void Dispose() => Release();

    private IFontHandle Create(float sizePx) =>
        uiBuilder.FontAtlas.NewDelegateFontHandle(e => e.OnPreBuild(tk => tk.AddDalamudDefaultFont(sizePx)));

    private void Release()
    {
        small?.Dispose();
        heading?.Dispose();
        title?.Dispose();
        display?.Dispose();
        small = heading = title = display = null;
    }
}
