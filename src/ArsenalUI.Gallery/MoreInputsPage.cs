using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Gallery;

/// <summary>Checkbox, radio group, range, tags, suggestions, colour, notes, shortcut and Eorzea time.</summary>
internal sealed class MoreInputsPage
{
    private static readonly string[] Weathers = ["Clear skies", "Fair skies", "Clouds", "Fog", "Wind", "Gales", "Rain", "Showers", "Thunder", "Thunderstorms", "Dust storms", "Heat waves", "Snow", "Blizzards", "Gloom"];
    private static readonly string[] Baits = ["Versatile Lure", "Lugworm", "Pill Bug", "Glowworm", "Heavy Steel Jig", "Shrimp Cage Feeder", "Brute Leech", "Spoon Worm", "Stonefly Larva", "Floating Minnow"];
    private static readonly string[] Speeds = ["Slow", "Normal", "Fast"];

    private bool notify = true;
    private bool sound;
    private int speed = 1;
    private float levelLow = 50f;
    private float levelHigh = 90f;
    private readonly List<string> weather = ["Fog", "Rain"];
    private readonly List<string> freeTags = ["spearfishing"];
    private string bait = string.Empty;
    private Vector4 colour = new(0.24f, 0.78f, 0.70f, 1f);
    private string note = "Bring Versatile Lure.\nCheck the weather twice.";
    private Hotkey shortcut = new(ImGuiKey.F, Ctrl: true, Shift: true);
    private int windowStart = 4;
    private int windowEnd = 8;

    public void Draw(ArFrame ar)
    {
        ar.Display("More inputs", "Choices, ranges, tags, suggestions, colours, notes, shortcuts and Eorzea time.");
        using (ar.Card("Choices", emphasis: true))
        {
            ar.Checkbox("Notify when a fish becomes available", ref notify);
            ar.Checkbox("Play a sound", ref sound);
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.Caption("Speed");
            ar.RadioGroup("speed", ref speed, Speeds, horizontal: true);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.RangeSlider("Level range", ref levelLow, ref levelHigh, 1f, 100f);
        }

        ar.Gap();
        using (ar.Card("Tags and suggestions"))
        {
            ar.TagInput("Weather", weather, Weathers, "Add a weather");
            ar.Caption("Type to see suggestions; Backspace in the empty field removes the last tag.");
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.TagInput("Free tags", freeTags, hint: "Type and press Enter");
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.AutoComplete("Bait", ref bait, Baits, "Start typing a bait");
        }

        ar.Gap();
        using (ar.Card("Colour and notes"))
        {
            ar.ColorField("Marker colour", ref colour);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.TextArea("Notes", ref note, 2000, 4);
        }

        ar.Gap();
        using (ar.Card("Shortcut"))
        {
            ar.HotkeyField("Open the plugin", ref shortcut);
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ImGui.TextUnformatted("Key caps in text:");
            ImGui.SameLine();
            ar.Keys(shortcut);
            if (shortcut.IsPressed())
            {
                ar.Caption("Pressed.");
            }
        }

        ar.Gap();
        using (ar.Card("Eorzea time"))
        {
            ar.EorzeaClock();
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.EorzeaWindow("Bite window (drag across the hours)", ref windowStart, ref windowEnd);
            ar.Caption($"From {windowStart:00}:00 to {windowEnd:00}:00 ET");
        }
    }
}
