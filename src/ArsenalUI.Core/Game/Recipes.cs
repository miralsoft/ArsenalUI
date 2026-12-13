namespace ArsenalUI.Core.Game;

/// <summary>
/// A recipe or an ingredient: what it is, how many go into the recipe above it, how many one craft
/// gives, and what it is made of. A leaf, with no ingredients, is gathered or bought.
/// </summary>
/// <param name="Name">The name, also the key for counting what the player has.</param>
/// <param name="IconId">The item icon, or null.</param>
/// <param name="Quantity">How many go into the recipe above; for the top one, how many are wanted.</param>
public sealed record RecipeNode(string Name, uint? IconId, int Quantity)
{
    /// <summary>How many one craft gives; at least 1.</summary>
    public int Yield { get; init; } = 1;

    /// <summary>What it is made of; empty for a material.</summary>
    public IReadOnlyList<RecipeNode> Ingredients { get; init; } = [];
}

/// <summary>A node of a recipe with the totals for a wanted amount.</summary>
/// <param name="Node">The recipe node.</param>
/// <param name="Needed">How many are needed in all for the wanted amount above.</param>
/// <param name="Crafts">How many times it has to be crafted; 0 for a material.</param>
/// <param name="Children">Its ingredients with their totals.</param>
public sealed record RecipeTotal(RecipeNode Node, int Needed, int Crafts, IReadOnlyList<RecipeTotal> Children);

/// <summary>The arithmetic of recipe trees: totals through every level and the materials at the bottom.</summary>
public static class Recipes
{
    /// <summary>
    /// The totals of <paramref name="recipe"/> for its <see cref="RecipeNode.Quantity"/>: a node
    /// made <c>Yield</c> at a time is crafted <c>ceil(needed / yield)</c> times, and each craft takes
    /// every ingredient's quantity.
    /// </summary>
    public static RecipeTotal Expand(RecipeNode recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return Expand(recipe, recipe.Quantity);
    }

    /// <summary>
    /// The materials at the bottom of the tree, summed by name, in the order first met: what has
    /// to be gathered or bought.
    /// </summary>
    public static IReadOnlyList<(RecipeNode Material, int Needed)> Materials(RecipeTotal total)
    {
        ArgumentNullException.ThrowIfNull(total);
        var order = new List<string>();
        var sums = new Dictionary<string, (RecipeNode Node, int Needed)>(StringComparer.Ordinal);
        void Walk(RecipeTotal t)
        {
            if (t.Children.Count == 0)
            {
                if (sums.TryGetValue(t.Node.Name, out var sum))
                {
                    sums[t.Node.Name] = (sum.Node, sum.Needed + t.Needed);
                }
                else
                {
                    order.Add(t.Node.Name);
                    sums[t.Node.Name] = (t.Node, t.Needed);
                }

                return;
            }

            foreach (var child in t.Children)
            {
                Walk(child);
            }
        }

        Walk(total);
        return order.Select(name => (sums[name].Node, sums[name].Needed)).ToList();
    }

    private static RecipeTotal Expand(RecipeNode node, int needed)
    {
        if (node.Ingredients.Count == 0)
        {
            return new RecipeTotal(node, needed, 0, []);
        }

        var crafts = (int)Math.Ceiling(needed / (double)Math.Max(1, node.Yield));
        var children = node.Ingredients.Select(i => Expand(i, i.Quantity * crafts)).ToList();
        return new RecipeTotal(node, needed, crafts, children);
    }
}
