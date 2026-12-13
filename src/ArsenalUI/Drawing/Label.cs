namespace ArsenalUI.Drawing;

/// <summary>ImGui's label convention: what follows "##" is part of the identifier, not of the text.</summary>
internal static class Label
{
    /// <summary>The visible part of a label.</summary>
    public static ReadOnlySpan<char> Visible(string label)
    {
        var cut = label.AsSpan().IndexOf("##", StringComparison.Ordinal);
        return cut < 0 ? label : label.AsSpan(0, cut);
    }
}
