using System.Collections.Immutable;

namespace Anima;

internal record Decision(string Action, Provider? Source = null, Sample? Reviewed = null,
    bool Locked = false, bool Pending = false, string? BaselineHash = null,
    Bundle? Group = null, Bundle? Baseline = null)
{
    public string? Hold { get; init; }
    public BatchLane Lane => Hold switch { null => BatchLane.Pending, "Deferred" => BatchLane.Deferred, _ => BatchLane.Blocked };
    public bool Deferred => Action == "Deferred" || Lane == BatchLane.Deferred;
    public string? Scope { get; init; }
    public int Generation { get; init; }
    public ImmutableDictionary<string, Decision> Exceptions { get; init; } =
        ImmutableDictionary<string, Decision>.Empty;

    // Raw provider warnings stay visible on their tiles. Completion concerns
    // the actual selection, including explicit repairs, not the original pack.
    public string? SelectionWarning
    {
        get
        {
            if (Hold != null) return Hold;
            if (Pending || Group == null) return "Pending";
            if (Exceptions.Count == 0) return Group.Warning;
            var maps = new Dictionary<string, Sample>(Group.Maps);
            foreach (var (path, pick) in Exceptions)
            {
                if (pick.Reviewed?.Sha256 == null || pick.Source == null) return "Unchecked override";
                if (Bundle.IsNormal(path) &&
                    (maps.Keys.Any(p => Bundle.IsNormal(p) && p != path) ||
                     Baseline?.Maps.Keys.Any(p => Bundle.IsNormal(p) && p != path) == true))
                    return "Check normal type";
                maps[path] = pick.Reviewed;
            }
            return new Bundle(Group.Source, maps).Warning;
        }
    }

    public Dictionary<string, Decision> Included()
    {
        var result = Exceptions.ToDictionary();
        if (Group != null)
            foreach (var (path, sample) in Group.Included)
            {
                if (Bundle.IsNormal(path) && Exceptions.Keys.Any(Bundle.IsNormal)) continue;
                result.TryAdd(path, new(Action, Group.Source, sample, BaselineHash: Baseline?.Hash(path)));
            }
        return result;
    }
}

internal sealed class Review
{
    // Immutable roots share unchanged entries. A whole set (or pending batch)
    // is one history entry, including the acknowledgement of a newly added pack.
    internal record State(ImmutableDictionary<string, Decision> Decisions,
        ImmutableHashSet<(string Key, string Origin)> Exclusions);
    private State state = new(ImmutableDictionary<string, Decision>.Empty,
        ImmutableHashSet<(string, string)>.Empty);
    public State Snapshot => state;
    public static Review Restore(State saved) => new() { state = saved };
    public event Action? Edited;

    private readonly Stack<(string Key, State Value)> undo = [];
    private readonly Stack<(string Key, State Value)> redo = [];

    private void Save(string key, State next)
    {
        if (state == next) return;
        undo.Push((key, state));
        redo.Clear();
        state = next;
        Edited?.Invoke();
    }

    public string? Move(bool forward)
    {
        if (!(forward ? redo : undo).TryPop(out var entry)) return null;
        (forward ? undo : redo).Push((entry.Key, state));
        // Diagnostics discovered while drawing the following page should not
        // vanish when undoing the preceding approval.
        var restored = entry.Value.Decisions;
        foreach (var (key, current) in state.Decisions)
            if (current.Lane == BatchLane.Blocked && restored.TryGetValue(key, out var old) &&
                old == (current with { Hold = null }))
                restored = restored.SetItem(key, current);
        state = entry.Value with { Decisions = restored };
        Edited?.Invoke();
        return entry.Key;
    }

    // The modal dialog is the only editor while open. Keep the shared history
    // intact for the main window, including pre-existing redo on a no-op visit.
    public sealed class BatchHistory
    {
        private readonly Review review;
        private readonly int floor;
        private bool undidHere;

        public BatchHistory(Review review)
        {
            this.review = review;
            floor = review.undo.Count;
        }

        public bool CanUndo => review.undo.Count > floor;
        // A local edit clears the old redo stack before it can be undone.
        public bool CanRedo => undidHere && review.redo.Count > 0;

        public string? Move(bool forward)
        {
            if (forward ? !CanRedo : !CanUndo) return null;
            if (!forward) undidHere = true;
            return review.Move(forward);
        }
    }

    // A blocked preview is diagnostic state, not a user edit in the undo stack.
    public void Block(Proposal card)
    {
        if (card.Blocker == null || !ReferenceEquals(Get(card.Key), card.Pending) ||
            !card.Pending.Pending || card.Pending.Hold != null) return;
        state = state with { Decisions = state.Decisions.SetItem(card.Key, card.Pending with { Hold = card.Blocker }) };
        Edited?.Invoke();
    }

    public void Postpone(string key)
    {
        if (Get(key) is { Pending: true, Locked: false, Exceptions.Count: 0 } d)
            Choose(key, d with { Hold = "Deferred" });
    }

    public void Retry(IEnumerable<string> keys)
    {
        var next = state.Decisions;
        string? first = null;
        foreach (var key in keys)
            if (Get(key) is { Pending: true, Hold: not null, Locked: false, Exceptions.Count: 0, Source: { } p } d &&
                !Excluded(key, p))
            {
                first ??= key;
                next = next.SetItem(key, d with { Hold = null });
            }
        if (first != null) Save(first, state with { Decisions = next });
    }

    public bool HasWork => state.Decisions.Count > 0 || state.Exclusions.Count > 0;
    public int ReviewedCount => state.Decisions.Values.Count(d => d.Reviewed != null);
    public Decision? Get(string key) => state.Decisions.GetValueOrDefault(key);
    public bool Excluded(string key, Provider provider) => state.Exclusions.Contains((key, provider.Identity));

    public void Choose(string key, Decision? value)
    {
        if (Get(key)?.Locked == true || value?.Source != null && Excluded(key, value.Source)) return;
        Save(key, state with { Decisions = value == null ? state.Decisions.Remove(key) : state.Decisions.SetItem(key, value) });
    }

    public void Pick(string key, Bundle bundle, Bundle baseline, int generation)
    {
        if (!bundle.Included.Any()) return;
        var prior = Get(key);
        var choice = new Decision(bundle.Source.Id == 0 ? "Kept" : "Selected", bundle.Source,
            Group: bundle, Baseline: baseline) { Generation = generation };
        if (prior != null) choice = choice with { Exceptions = prior.Exceptions };
        Choose(key, choice);
    }

    public void Override(string key, string path, Decision? map)
    {
        var d = Get(key) ?? new Decision("Exceptions");
        if (map?.Source != null && Excluded(key, map.Source)) return;
        var exceptions = d.Exceptions;
        if (map != null && Bundle.IsNormal(path))
            exceptions = exceptions.RemoveRange(exceptions.Keys.Where(Bundle.IsNormal));
        exceptions = map == null ? exceptions.Remove(path) : exceptions.SetItem(path, map);
        Choose(key, exceptions.IsEmpty && d.Action == "Exceptions" ? null : d with { Exceptions = exceptions });
    }

    public void Defer(string key, int generation)
    {
        var d = Get(key) ?? new Decision("Deferred");
        Choose(key, d with { Action = "Deferred", Generation = generation, Group = null, Baseline = null, Source = null, Scope = null, Pending = false, Hold = null });
    }

    public void ToggleLock(string key)
    {
        if (Get(key) is Decision d)
            Save(key, state with { Decisions = state.Decisions.SetItem(key, d with { Locked = !d.Locked }) });
    }

    public void ToggleExclusion(string key, Provider provider)
    {
        var d = Get(key);
        if (d?.Locked == true || d?.Source?.Identity == provider.Identity ||
            d?.Exceptions.Values.Any(x => x.Source?.Identity == provider.Identity) == true) return;
        var value = (key, provider.Identity);
        Save(key, state with { Exclusions = Excluded(key, provider)
            ? state.Exclusions.Remove(value) : state.Exclusions.Add(value) });
    }

    public bool Eligible(string key, Provider source) =>
        !Excluded(key, source) && (Get(key) is null or { Pending: true, Hold: null, Locked: false, Exceptions.Count: 0 });

    // More specific proposals survive later broad defaults. Equal scopes
    // can be revised until the user explicitly approves the page.
    private static int Rank(string? scope) => scope switch
    {
        string s when s.StartsWith("Folder", StringComparison.Ordinal) => 2,
        string s when s.StartsWith("Category", StringComparison.Ordinal) => 1,
        _ => 0
    };

    public bool CanPropose(string key, Provider source, string scope) =>
        Eligible(key, source) && Rank(scope) >= Rank(Get(key)?.Scope);

    public bool Approve(IReadOnlyList<Proposal> page, int generation)
    {
        if (page.Count is 0 or > BatchQueue.Size || page.Select(p => p.Key).Distinct().Count() != page.Count) return false;
        var next = state.Decisions;
        foreach (var p in page)
        {
            if (p.Blocker != null || p.Pick == null || !ReferenceEquals(Get(p.Key), p.Pending) ||
                !p.Pending.Pending || !Eligible(p.Key, p.Pick.Source) ||
                p.Pending.Source?.Identity != p.Pick.Source.Identity) return false;
            next = next.SetItem(p.Key, new Decision("Selected", p.Pick.Source, Group: p.Pick,
                Baseline: p.Current) { Generation = generation, Scope = p.Pending.Scope });
        }
        Save(page[0].Key, state with { Decisions = next });
        return true;
    }

    public void Apply(IEnumerable<string> keys, Provider source, string scope = "Provider")
    {
        var result = state.Decisions;
        string? first = null;
        foreach (string key in keys)
            if (CanPropose(key, source, scope))
            {
                first ??= key;
                result = result.SetItem(key, new Decision("Default", source, Pending: true) { Scope = scope });
            }
        if (first != null) Save(first, state with { Decisions = result });
    }

    public static bool Matches(Decision choice, Provider source, Sample sample) =>
        choice.Source?.Identity == source.Identity && choice.Source.Kind == source.Kind &&
        choice.Reviewed?.Sha256 != null && choice.Reviewed.Sha256 == sample.Sha256 &&
        choice.Reviewed.Size == sample.Size && choice.Reviewed.Member == sample.Member;
}
