using ArsenalUI.GameUi;
using Dalamud.Plugin.Services;

namespace ArsenalUI.Gallery;

/// <summary>An overlay placed beside the game's item tooltip, as Eorzea Arsenal shows its BiS note.</summary>
internal sealed class TooltipOverlay : ArsenalOverlay
{
    public TooltipOverlay(ArsenalUi ui, IGameGui gameGui)
        : base(ui, "Tooltip overlay", "item-tooltip")
    {
        Placement = new AddonAnchor(gameGui, "ItemDetail", AnchorSide.Right);
        Locked = true;
        BackgroundOpacity = 0.95f;
    }

    protected override void DrawContent(ArFrame ar)
    {
        ar.Heading("Best in slot");
        ar.Badge("In your target set", BadgeState.Ok, compact: true);
        ar.Caption("Placed by AddonAnchor next to the game's tooltip.");
    }
}
