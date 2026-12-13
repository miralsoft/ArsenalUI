namespace ArsenalUI.Gallery;

/// <summary>A small frameless overlay for the game screen: the Eorzea time and the next alarm.</summary>
internal sealed class GalleryOverlay : ArsenalOverlay
{
    private static readonly (int Start, int End)[] Windows = [(4, 8), (16, 20), (22, 2)];

    public GalleryOverlay(ArsenalUi ui)
        : base(ui, "Gallery overlay", "clock")
    {
    }

    protected override void DrawContent(ArFrame ar)
    {
        ar.EorzeaClock();
        ar.StatusDot(StatusKind.Online, "Crimson Kelp window");
        ar.EorzeaDial(Windows, 96f);
    }
}
