namespace Anima.Viewer;

// Choose once per review scope. Scrolling, inspecting, or picking a card never
// recomputes the mapping shared by the header, previews and number keys.
internal static class ProviderColumns
{
    public static int[] Rank(TextureSet[] rows, Review review, bool newestFirst, TextureSet? focus = null)
    {
        Dictionary<int, int> saved = [], changed = [], added = [], coverage = [];
        foreach (var row in rows)
        {
            var choice = review.Get(row.Key);
            foreach (var (id, source) in row.Sources)
            {
                var provider = source.Provider;
                if (review.Excluded(row.Key, provider)) continue;
                void Count(Dictionary<int, int> scores) => scores[id] = scores.GetValueOrDefault(id) + 1;
                Count(coverage);
                if (choice?.Source?.Identity == provider.Identity) Count(saved);
                if (row.ChangedSources.Contains(id) ||
                    choice?.Exceptions.Values.Any(e => e.Source?.Identity == provider.Identity) == true ||
                    choice?.Group is { } pick && pick.Source.Identity == provider.Identity &&
                        row.Results.TryGetValue(id, out var now) && !pick.SameRead(now))
                    Count(changed);
                if (row.AddedSources.Contains(provider.Reference)) Count(added);
            }
        }
        static IEnumerable<int> Best(Dictionary<int, int> scores) =>
            scores.Keys.OrderByDescending(i => scores[i]).ThenBy(i => i);
        var priority = Best(newestFirst ? added : changed).Concat(Best(newestFirst ? changed : added));
        // Early v1 files have an addition generation but no individual source IDs.
        if (newestFirst && added.Count == 0)
            priority = priority.Concat(coverage.Keys.Where(id => !saved.ContainsKey(id)).OrderDescending());
        // A broad queue may open on a road even if most of its sets are landscapes.
        // Anchor the first page to that initial comparison, then use scope coverage.
        int[] first = focus == null ? [] : Rank([focus], review, newestFirst);
        return first.Concat(Best(saved).Take(1)).Concat(priority).Concat(Best(saved))
            .Concat(Best(coverage)).Distinct().ToArray();
    }

    public static (int Columns, int Rows) Grid(int count) => count switch
    {
        <= 3 => (Math.Max(1, count), 1),
        4 => (2, 2),
        _ => (3, 2)
    };

    public static int[][] Pages(int[] available, int[] relevant, int pin, int filter, int panes = 4) =>
        Pages(available, relevant, pin == 0 ? [] : [pin], filter, panes);

    public static int[][] Pages(int[] available, int[] relevant, int[] pins, int filter, int panes)
    {
        if (filter != 0) return [[0, filter]];
        if (panes is < 2 or > 6) throw new ArgumentOutOfRangeException(nameof(panes));
        var remaining = available.ToHashSet();
        var pinned = pins.Where(remaining.Contains).Distinct().ToArray();
        // Reserve a rotating slot even when a smaller layout cannot fit every pin.
        int[] prefix = [0, .. pinned.Take(panes - 2)];
        remaining.ExceptWith(prefix);
        int count = panes - prefix.Length;
        var preferred = pinned.Concat(relevant).Where(remaining.Remove).ToArray();
        var pages = preferred.Chunk(count).Concat(available.Where(remaining.Contains).Chunk(count));
        return pages.Select(page => prefix.Concat(page).ToArray()).DefaultIfEmpty(prefix).ToArray();
    }
}

// A visual filter for one Inspect visit. No reference to Review or the project.
internal sealed class Shortlist
{
    private string? key;
    public HashSet<Guid> Hidden { get; } = [];

    public void Enter(string? next)
    {
        if (key != next) Hidden.Clear();
        key = next;
    }

    public int[] Visible(int[] page, Func<int, Guid> reference) =>
        Hidden.Count == 0 ? page : page.Where(i => i == 0 || !Hidden.Contains(reference(i))).ToArray();
}
