namespace Anima;

// Paths are normalized index keys. Source numbers are for display only and may
// move when a nested archive appears or disappears during a refresh.
internal record Decision(string Action, Provider? Source = null, Sample? Reviewed = null,
    bool Locked = false, bool Pending = false, string? BaselineHash = null);

internal sealed class Review
{
    private readonly Dictionary<string, Decision> decisions = [];
    private readonly HashSet<(string Path, string Origin)> exclusions = [];
    public bool HasWork => decisions.Count > 0 || exclusions.Count > 0;
    public int ReviewedCount { get; private set; }
    public Decision? Get(string path) => decisions.GetValueOrDefault(path);
    public bool Excluded(string path, Provider provider) => exclusions.Contains((path, provider.Origin));

    public void Choose(string path, Decision? value)
    {
        var old = Get(path);
        if (old?.Locked == true || (value?.Source != null && Excluded(path, value.Source))) return;
        if (old?.Reviewed != null) ReviewedCount--;
        if (value?.Reviewed != null) ReviewedCount++;
        if (value == null) decisions.Remove(path);
        else decisions[path] = value;
    }

    public void ToggleLock(string path)
    {
        if (Get(path) is Decision d) decisions[path] = d with { Locked = !d.Locked };
    }

    public void ToggleExclusion(string path, Provider provider)
    {
        var d = Get(path);
        if (d?.Locked == true || d?.Source?.Origin == provider.Origin) return;
        if (!exclusions.Remove((path, provider.Origin))) exclusions.Add((path, provider.Origin));
    }

    public bool Eligible(string path, Provider source) =>
        !Excluded(path, source) && Get(path) is null or { Pending: true, Locked: false };

    // A default is a proposal. It does not claim the user saw any bytes.
    public void Apply(IEnumerable<string> paths, Provider source)
    {
        foreach (string path in paths)
            if (Eligible(path, source))
                decisions[path] = new("Default", source, Pending: true);
    }

    public static bool Matches(Decision choice, Provider source, Sample sample) =>
        choice.Source?.Origin == source.Origin && choice.Source.Kind == source.Kind &&
        choice.Reviewed?.Sha256 != null && choice.Reviewed.Sha256 == sample.Sha256 &&
        choice.Reviewed.Member == sample.Member;
}
