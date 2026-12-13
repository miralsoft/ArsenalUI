namespace ArsenalUI.Core.Editing;

/// <summary>
/// A selection of several entries as file managers keep it: a click chooses one, Ctrl and a click
/// adds or takes away one, Shift and a click chooses the range from the last plain click, Ctrl+A
/// chooses all. Keys stay valid across sorting because the range is taken in the current order.
/// </summary>
/// <typeparam name="TKey">What identifies an entry.</typeparam>
public sealed class MultiSelection<TKey>
    where TKey : notnull
{
    private readonly HashSet<TKey> selected;
    private TKey? anchor;
    private bool hasAnchor;

    /// <summary>An empty selection comparing keys with <paramref name="comparer"/>.</summary>
    public MultiSelection(IEqualityComparer<TKey>? comparer = null) => selected = new HashSet<TKey>(comparer);

    /// <summary>The chosen keys.</summary>
    public IReadOnlySet<TKey> Selected => selected;

    /// <summary>How many are chosen.</summary>
    public int Count => selected.Count;

    /// <summary>Whether <paramref name="key"/> is chosen.</summary>
    public bool Contains(TKey key) => selected.Contains(key);

    /// <summary>
    /// Applies a click on <paramref name="key"/> with the modifiers held; <paramref name="order"/> is
    /// the entries as shown, for a range.
    /// </summary>
    public void Click(TKey key, bool ctrl, bool shift, IReadOnlyList<TKey> order)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (shift && hasAnchor)
        {
            var from = IndexOf(order, anchor!);
            var to = IndexOf(order, key);
            if (from >= 0 && to >= 0)
            {
                if (!ctrl)
                {
                    selected.Clear();
                }

                for (var i = Math.Min(from, to); i <= Math.Max(from, to); i++)
                {
                    selected.Add(order[i]);
                }

                return;
            }
        }

        if (ctrl)
        {
            if (!selected.Remove(key))
            {
                selected.Add(key);
            }
        }
        else
        {
            selected.Clear();
            selected.Add(key);
        }

        anchor = key;
        hasAnchor = true;
    }

    /// <summary>Chooses every entry of <paramref name="order"/>.</summary>
    public void SelectAll(IEnumerable<TKey> order)
    {
        ArgumentNullException.ThrowIfNull(order);
        foreach (var key in order)
        {
            selected.Add(key);
        }
    }

    /// <summary>Chooses nothing.</summary>
    public void Clear()
    {
        selected.Clear();
        hasAnchor = false;
    }

    /// <summary>Drops chosen keys that are no longer among <paramref name="existing"/>, after entries went away.</summary>
    public void KeepOnly(IEnumerable<TKey> existing)
    {
        ArgumentNullException.ThrowIfNull(existing);
        selected.IntersectWith(existing);
    }

    private int IndexOf(IReadOnlyList<TKey> order, TKey key)
    {
        for (var i = 0; i < order.Count; i++)
        {
            if (selected.Comparer.Equals(order[i], key))
            {
                return i;
            }
        }

        return -1;
    }
}

/// <summary>Sorting with some entries kept at the top, such as the one being worked on now.</summary>
public static class Pinning
{
    /// <summary>Sorts <paramref name="items"/> in place by <paramref name="comparison"/>, pinned entries first; stable within each part.</summary>
    public static void Sort<T>(List<T> items, Func<T, bool> pinned, Comparison<T> comparison)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(pinned);
        ArgumentNullException.ThrowIfNull(comparison);
        var indexed = items.Select((item, index) => (item, index, pin: pinned(item))).ToList();
        indexed.Sort((a, b) =>
        {
            if (a.pin != b.pin)
            {
                return a.pin ? -1 : 1;
            }

            var byValue = comparison(a.item, b.item);
            return byValue != 0 ? byValue : a.index.CompareTo(b.index);
        });
        for (var i = 0; i < items.Count; i++)
        {
            items[i] = indexed[i].item;
        }
    }
}
