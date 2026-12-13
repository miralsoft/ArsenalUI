using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Gallery;

/// <summary>Popover, drawer, toasts with an action, the notification history and a guided tour.</summary>
internal sealed class OverlaysPage
{
    private static readonly TourStep[] Tour =
    [
        new("tour-popover", "Details on demand", "A popover opens at its element and closes when you click elsewhere."),
        new("tour-drawer", "A drawer for longer forms", "It slides in from the right; the content stays where it was."),
        new("tour-toast", "Undo instead of asking", "A toast with an action lets the player take a step back."),
    ];

    private readonly ArsenalWindow window;
    private int removed;
    private bool drawerSwitch = true;
    private string drawerName = "Silver Lantern Eel";

    public OverlaysPage(ArsenalWindow window) => this.window = window;

    public void Draw(ArFrame ar)
    {
        ar.Display("Overlays", "Popover, drawer, toasts with an action, the notification history behind the bell, and a guided tour.");

        using (ar.Card("Popover", emphasis: true))
        {
            ar.Button("Click for details", ButtonKind.Tonal);
            ar.TourTarget("tour-popover");
            if (ar.BeginPopover("##details"))
            {
                ar.Heading("Silver Lantern Eel");
                ar.KeyValue("Place", "Moonlit Shallows");
                ar.KeyValue("Bait", "Glowworm");
                ar.KeyValue("Window", "02:00 to 04:00 ET");
                ar.EndPopover();
            }

            ImGui.SameLine(0f, ar.Px(16f));
            ar.Button("Hover for a preview", ButtonKind.Text);
            if (ar.BeginPopover("##preview", onHover: true))
            {
                ar.Paragraph("A hover popover closes when the pointer leaves the element and the popover.");
                ar.EndPopover();
            }
        }

        ar.Gap();
        using (ar.Card("Drawer"))
        {
            if (ar.Button("Edit the fish", ButtonKind.Tonal))
            {
                window.OpenDrawer("Edit the fish", DrawDrawer);
            }

            ar.TourTarget("tour-drawer");
        }

        ar.Gap();
        using (ar.Card("Toasts with an action and the history"))
        {
            if (ar.Button("Remove a fish", ButtonKind.Danger))
            {
                removed++;
                window.ShowToast("Fish removed from the list.", ToastKind.Info, 6f, "Undo", () =>
                {
                    removed--;
                    window.ShowToast("Restored.", ToastKind.Success);
                });
            }

            ar.TourTarget("tour-toast");
            ImGui.SameLine();
            ar.Caption($"Removed: {removed}. The bell in the title bar keeps the last thirty toasts.");
        }

        ar.Gap();
        using (ar.Card("Guided tour"))
        {
            if (ar.Button("Start the tour"))
            {
                window.StartTour(Tour);
            }
        }
    }

    private void DrawDrawer(ArFrame ar)
    {
        ar.TextField("Name", ref drawerName, 64);
        ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
        ar.Switch("Show in the list", ref drawerSwitch);
        ImGui.Dummy(new Vector2(0f, ar.Px(12f)));
        if (ar.Button("Save"))
        {
            window.CloseDrawer();
            window.ShowToast("Saved.", ToastKind.Success);
        }

        ImGui.SameLine();
        if (ar.Button("Cancel", ButtonKind.Text))
        {
            window.CloseDrawer();
        }
    }
}
