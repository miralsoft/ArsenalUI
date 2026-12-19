using ArsenalUI.Core.Themes;
using ArsenalUI.Core.Typography;
using Dalamud.Interface;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;

namespace ArsenalUI.Drawing;

/// <summary>
/// One font handle per type role, built through the plugin's own font atlas, so they belong to the
/// plugin and are released with the host. Each role takes its face from the theme
/// (<c>font.body</c>, <c>font.display</c>, <c>font.numeric</c>): Dalamud's own font, one of the
/// embedded OFL faces, or one of the game's fonts. Embedded faces get the glyphs they lack, such as
/// Japanese, merged in from Dalamud. Only the faces the active theme names are loaded. A handle that
/// is not built yet is not pushed: text uses the current font for a frame or two.
/// </summary>
internal sealed class FontSet : IDisposable
{
    // Latin, Latin-1, Latin Extended-A, general punctuation, the euro sign; zero-terminated pairs.
    private static readonly ushort[] GlyphRanges = [0x0020, 0x00FF, 0x0100, 0x017F, 0x2000, 0x206F, 0x20AC, 0x20AC, 0x2190, 0x2199, 0];

    // What the game's own font supplies and an embedded face lacks: CJK punctuation, kana, the CJK
    // ideographs and full-width forms. Merged from the game font, as Dalamud's own font does.
    private static readonly ushort[] GameGlyphRanges = [0x3000, 0x30FF, 0x3400, 0x4DBF, 0x4E00, 0x9FFF, 0xFF00, 0xFFEF, 0];

    private readonly IUiBuilder uiBuilder;
    private readonly Action<string> report;
    private readonly IFontHandle?[] roles = new IFontHandle?[Enum.GetValues<FontRole>().Length];
    private readonly Dictionary<string, byte[]> files = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IFontHandle> previews = new(StringComparer.Ordinal);
    private (string Body, string Display, string Numeric, float BodySize, float Small, float Heading, float Title, float Large) built;
    private bool any;

    public FontSet(IUiBuilder uiBuilder, ThemeStyle style, Action<string> report)
    {
        this.uiBuilder = uiBuilder;
        this.report = report;
        Update(style);
    }

    /// <summary>The icon font, for title bar buttons.</summary>
    public IFontHandle Icons => uiBuilder.IconFontHandle;

    /// <summary>
    /// Builds the handles the theme asks for, keeping them while nothing changed. Cheap enough to
    /// call every frame: it compares a handful of values, so a change of the player's text size in
    /// Dalamud is picked up at once.
    /// </summary>
    public void Update(ThemeStyle style)
    {
        var sizes = TypeSizes.Derive(uiBuilder.FontDefaultSizePx, style.TypeScale, style.BodySize, style.SmallSize, style.HeadingSize, style.TitleSize, style.DisplaySize);
        (string FontBody, string FontDisplay, string FontNumeric, float BodySize, float SmallSize, float HeadingSize, float TitleSize, float DisplaySize) wanted =
            (style.FontBody, style.FontDisplay, style.FontNumeric, sizes.Body, sizes.Small, sizes.Heading, sizes.Title, sizes.Display);
        if (any && wanted == built)
        {
            return;
        }

        ReleaseRoles();
        built = wanted;
        any = true;
        var body = FontFaces.Find(wanted.FontBody);
        var display = FontFaces.Find(wanted.FontDisplay);
        var numeric = FontFaces.Find(wanted.FontNumeric);

        // Dalamud's own font at the player's size is what ImGui draws anyway: no handle, no push.
        var hostSize = MathF.Abs(wanted.BodySize - uiBuilder.FontDefaultSizePx) < 0.05f;
        roles[(int)FontRole.Body] = body.Source == FontSource.Default && hostSize ? null : Create(body, wanted.BodySize);
        roles[(int)FontRole.Small] = Create(body, wanted.SmallSize);
        roles[(int)FontRole.Heading] = Create(display, wanted.HeadingSize);
        roles[(int)FontRole.Title] = Create(display, wanted.TitleSize);
        roles[(int)FontRole.Display] = Create(display, wanted.DisplaySize);
        roles[(int)FontRole.Numeric] = numeric.Source == FontSource.Default && hostSize ? null : Create(numeric, wanted.BodySize);
    }

    /// <summary>The handle for a role, or null where the current font is right.</summary>
    public IFontHandle? For(FontRole role) => roles[(int)role];

    /// <summary>
    /// A face at the body size, for a font picker's preview. Built on first request and kept until
    /// the host is disposed; only an open font picker asks for these.
    /// </summary>
    public IFontHandle Preview(FontFace face)
    {
        if (!previews.TryGetValue(face.Id, out var handle))
        {
            handle = Create(face, uiBuilder.FontDefaultSizePx);
            previews[face.Id] = handle;
        }

        return handle;
    }

    /// <summary>Why a face could not be built, one line per failed handle; empty when all are fine.</summary>
    public IEnumerable<string> LoadErrors()
    {
        foreach (var handle in roles.Concat(previews.Values))
        {
            if (handle?.LoadException is { } error)
            {
                yield return error.Message;
            }
        }
    }

    public void Dispose()
    {
        ReleaseRoles();
        foreach (var handle in previews.Values)
        {
            handle.Dispose();
        }

        previews.Clear();
        files.Clear();
    }

    private IFontHandle Create(FontFace face, float sizePx)
    {
        switch (face.Source)
        {
            case FontSource.Game when Enum.TryParse<GameFontFamily>(face.GameFamily, out var family):
                return uiBuilder.FontAtlas.NewGameFontHandle(new GameFontStyle(family, sizePx));

            case FontSource.Embedded when Read(face) is { } bytes:
                return uiBuilder.FontAtlas.NewDelegateFontHandle(e => e.OnPreBuild(tk =>
                {
                    var font = tk.AddFontFromMemory(bytes, new SafeFontConfig { SizePx = sizePx, GlyphRanges = GlyphRanges }, face.Name);
                    tk.AddGameGlyphs(new GameFontStyle(GameFontFamily.Axis, sizePx), GameGlyphRanges, font);
                    tk.AttachExtraGlyphsForDalamudLanguage(new SafeFontConfig { SizePx = sizePx, MergeFont = font });
                }));

            case FontSource.Game:
                report($"The game font '{face.GameFamily}' is not known to this Dalamud; Dalamud's own font is used instead.");
                break;
        }

        return uiBuilder.FontAtlas.NewDelegateFontHandle(e => e.OnPreBuild(tk => tk.AddDalamudDefaultFont(sizePx)));
    }

    private byte[]? Read(FontFace face)
    {
        if (files.TryGetValue(face.Id, out var cached))
        {
            return cached;
        }

        using var stream = typeof(FontSet).Assembly.GetManifestResourceStream($"ArsenalUI.Fonts.{face.File}");
        if (stream is null)
        {
            report($"The font file '{face.File}' is missing from ArsenalUI; Dalamud's own font is used instead.");
            return null;
        }

        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        files[face.Id] = bytes;
        return bytes;
    }

    private void ReleaseRoles()
    {
        for (var i = 0; i < roles.Length; i++)
        {
            roles[i]?.Dispose();
            roles[i] = null;
        }
    }
}
